using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Collections.Generic;
using System.Globalization;

public class SonarApiClient
{
    private TrayApplicationContext context;

    public SonarApiClient(TrayApplicationContext context)
    {
        this.context = context;
    }

    public string MakeSonarRequest(string method, string path, string payload = null, int retryCount = 1)
    {
        Program.Log(string.Format("MakeSonarRequest: {0} {1}", method, path));
        for (int i = 0; i <= retryCount; i++)
        {
            try
            {
                string url = "http://127.0.0.1:" + context.sonarPort + path;
                Program.Log("MakeSonarRequest: Creating HttpWebRequest to " + url);
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = method;
                request.Timeout = 3000;
                
                if (payload != null)
                {
                    request.ContentType = "application/json";
                    using (var streamWriter = new StreamWriter(request.GetRequestStream()))
                    {
                        streamWriter.Write(payload);
                    }
                }
                
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                {
                    string res = reader.ReadToEnd();
                    Program.Log("MakeSonarRequest: Request succeeded.");
                    return res;
                }
            }
            catch (WebException ex)
            {
                Program.Log(string.Format("MakeSonarRequest WebException (retry={0}): {1}", i, ex.Message));
                if (i < retryCount)
                {
                    Program.Log("MakeSonarRequest: Retrying port discovery...");
                    context.DiscoverSonarPort();
                }
                else
                {
                    Program.Log("MakeSonarRequest: Retries exhausted, throwing.");
                    throw;
                }
            }
        }
        throw new Exception("Request failed after retries.");
    }

    public float ParseVolume(string json, string channel)
    {
        int idx = json.IndexOf("\"" + channel + "\"");
        if (idx == -1 && channel == "master")
        {
            idx = json.IndexOf("\"masters\"");
            if (idx == -1) return 0f;
        }
        if (idx == -1) return 0f;
        
        int volIdx = json.IndexOf("\"volume\":", idx);
        if (volIdx == -1) return 0f;
        int start = volIdx + 9;
        int end = json.IndexOfAny(new char[] { ',', '}' }, start);
        if (end == -1) return 0f;
        string volStr = json.Substring(start, end - start);
        float val;
        if (float.TryParse(volStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out val))
        {
            return val;
        }
        return 0f;
    }

    public bool ParseMute(string json, string channel)
    {
        int idx = json.IndexOf("\"" + channel + "\"");
        if (idx == -1 && channel == "master")
        {
            idx = json.IndexOf("\"masters\"");
            if (idx == -1) return false;
        }
        if (idx == -1) return false;
        
        int muteIdx = json.IndexOf("\"muted\":", idx);
        if (muteIdx == -1) return false;
        int start = muteIdx + 8;
        int end = json.IndexOfAny(new char[] { ',', '}' }, start);
        if (end == -1) return false;
        string muteStr = json.Substring(start, end - start).Trim().ToLower();
        return muteStr == "true";
    }

    public float ParseChatMix(string json)
    {
        int balIdx = json.IndexOf("\"balance\":");
        if (balIdx == -1) return 0f;
        int start = balIdx + 10;
        int end = json.IndexOfAny(new char[] { ',', '}' }, start);
        if (end == -1) return 0f;
        string balStr = json.Substring(start, end - start).Trim();
        float val;
        if (float.TryParse(balStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out val))
        {
            return val;
        }
        return 0f;
    }

    public string ParseRedirection(string json, string channelId)
    {
        string idSearch = "\"id\":\"" + channelId + "\"";
        int idIdx = json.IndexOf(idSearch);
        if (idIdx == -1) return null;
        
        string devKey = "\"deviceId\":\"";
        int devIdx = json.IndexOf(devKey, idIdx);
        if (devIdx == -1) return null;
        
        int nextIdIdx = json.IndexOf("\"id\":\"", idIdx + idSearch.Length);
        if (nextIdIdx != -1 && devIdx > nextIdIdx) return null;
        
        int valStart = devIdx + devKey.Length;
        int valEnd = json.IndexOf("\"", valStart);
        if (valEnd == -1) return null;
        
        return json.Substring(valStart, valEnd - valStart);
    }

    public string ParseConfigName(string json, string channelId)
    {
        string searchKey = "\"virtualAudioDevice\":\"" + channelId + "\"";
        int deviceIdx = json.IndexOf(searchKey);
        if (deviceIdx == -1) return "Custom";
        
        int nameIdx = json.LastIndexOf("\"name\":", deviceIdx);
        if (nameIdx == -1) return "Custom";
        
        int valStart = json.IndexOf("\"", nameIdx + 7);
        if (valStart == -1) return "Custom";
        int valEnd = json.IndexOf("\"", valStart + 1);
        if (valEnd == -1) return "Custom";
        
        return json.Substring(valStart + 1, valEnd - valStart - 1);
    }

    public Dictionary<string, List<FallbackDevice>> ParseFallbackLists(string json)
    {
        var dict = new Dictionary<string, List<FallbackDevice>>();
        string[] keys = { "game", "chatRender", "chatCapture", "media", "aux" };
        
        foreach (var key in keys)
        {
            var list = new List<FallbackDevice>();
            string searchKey = "\"" + key + "\":[";
            int startIdx = json.IndexOf(searchKey);
            if (startIdx == -1) continue;
            
            int arrayStart = startIdx + searchKey.Length;
            int arrayEnd = json.IndexOf("],", arrayStart);
            if (arrayEnd == -1) arrayEnd = json.IndexOf("]", arrayStart);
            if (arrayEnd == -1) continue;
            
            string arrayContent = json.Substring(arrayStart, arrayEnd - arrayStart);
            
            int pos = 0;
            while (true)
            {
                int labelIdx = arrayContent.IndexOf("\"label\":", pos);
                if (labelIdx == -1) break;
                
                int lblStart = arrayContent.IndexOf("\"", labelIdx + 8);
                if (lblStart == -1) break;
                int lblEnd = arrayContent.IndexOf("\"", lblStart + 1);
                if (lblEnd == -1) break;
                string label = arrayContent.Substring(lblStart + 1, lblEnd - lblStart - 1);
                
                int idIdx = arrayContent.IndexOf("\"id\":", lblEnd);
                if (idIdx == -1) break;
                int idStart = arrayContent.IndexOf("\"", idIdx + 5);
                if (idStart == -1) break;
                int idEnd = arrayContent.IndexOf("\"", idStart + 1);
                if (idEnd == -1) break;
                string id = arrayContent.Substring(idStart + 1, idEnd - idStart - 1);
                
                int exclIdx = arrayContent.IndexOf("\"isExcluded\":", idEnd);
                bool isExcluded = false;
                if (exclIdx != -1)
                {
                    int nextLabel = arrayContent.IndexOf("\"label\":", idEnd);
                    if (nextLabel == -1 || exclIdx < nextLabel)
                    {
                        int valStart = exclIdx + 13;
                        int valEnd = arrayContent.IndexOfAny(new char[] { ',', '}' }, valStart);
                        if (valEnd != -1)
                        {
                            string val = arrayContent.Substring(valStart, valEnd - valStart).Trim().ToLower();
                            isExcluded = (val == "true");
                        }
                    }
                }
                
                list.Add(new FallbackDevice { Label = label, Id = id, IsExcluded = isExcluded });
                pos = idEnd;
            }
            
            dict[key] = list;
        }
        return dict;
    }

    public string ParseFriendlyNameFromList(string json, string key, string deviceId)
    {
        string searchKey = "\"" + key + "\":[";
        int startIdx = json.IndexOf(searchKey);
        if (startIdx == -1) return "Device";
        
        int arrayStart = startIdx + searchKey.Length;
        int arrayEnd = json.IndexOf("],", arrayStart);
        if (arrayEnd == -1) arrayEnd = json.IndexOf("]", arrayStart);
        if (arrayEnd == -1) return "Device";
        
        string arrayContent = json.Substring(arrayStart, arrayEnd - arrayStart);
        
        int devIdx = arrayContent.IndexOf(deviceId);
        if (devIdx == -1) return "Device";
        
        int labelIdx = arrayContent.LastIndexOf("\"label\":", devIdx);
        if (labelIdx == -1) return "Device";
        
        int lblStart = arrayContent.IndexOf("\"", labelIdx + 8);
        if (lblStart == -1) return "Device";
        int lblEnd = arrayContent.IndexOf("\"", lblStart + 1);
        if (lblEnd == -1) return "Device";
        
        string fullLabel = arrayContent.Substring(lblStart + 1, lblEnd - lblStart - 1);
        
        if (fullLabel.Contains("Speakers")) return "Speakers";
        if (fullLabel.Contains("Headphones")) return "Headphones";
        if (fullLabel.Contains("Headset")) return "Headset";
        
        if (fullLabel.Length > 10) return fullLabel.Substring(0, 8) + "..";
        return fullLabel;
    }

    public void SendVolumeUpdate(string channel, int value)
    {
        float volFloat = value / 100f;
        string volStr = volFloat.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        ThreadPool.QueueUserWorkItem((state) => {
            try
            {
                MakeSonarRequest("PUT", "/volumeSettings/classic/" + channel + "/Volume/" + volStr);
            }
            catch (Exception ex)
            {
                Program.Log("Volume update error: " + ex.Message);
            }
        });
    }

    public void SendMuteUpdate(string channel, bool muted)
    {
        ThreadPool.QueueUserWorkItem((state) => {
            try
            {
                MakeSonarRequest("PUT", "/volumeSettings/classic/" + channel + "/Mute/" + muted.ToString().ToLower());
            }
            catch (Exception ex)
            {
                Program.Log("Mute update error: " + ex.Message);
            }
        });
    }

    public void SendChatMixUpdate(int val)
    {
        float balFloat = val / 100f;
        string balStr = balFloat.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        ThreadPool.QueueUserWorkItem((state) => {
            try
            {
                MakeSonarRequest("PUT", "/chatMix?balance=" + balStr);
            }
            catch (Exception ex)
            {
                Program.Log("Chatmix update error: " + ex.Message);
            }
        });
    }

    public void RedirectDevice(string channel, string deviceId)
    {
        string redirChannel = channel;
        if (channel == "chatRender") redirChannel = "chat";
        else if (channel == "chatCapture") redirChannel = "mic";

        ThreadPool.QueueUserWorkItem((state) => {
            try
            {
                MakeSonarRequest("PUT", "/ClassicRedirections/" + redirChannel + "/deviceId/" + deviceId);
            }
            catch (Exception ex)
            {
                Program.Log("Device redirection error: " + ex.Message);
            }
        });
    }
}
