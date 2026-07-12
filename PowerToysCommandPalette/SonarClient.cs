using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace PowerToys.SonarExtension;

public static class SonarClient
{
    private static string _sonarPort = "";
    private static string _ggAddress = "";
    private static readonly HttpClient _httpClient = new HttpClient();

    static SonarClient()
    {
        // Ignore certificate verification for SteelSeries Engine local HTTPS endpoints
        ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
        _httpClient.Timeout = TimeSpan.FromSeconds(2);
    }

    public static async Task<bool> InitAsync()
    {
        if (!string.IsNullOrEmpty(_sonarPort)) return true;

        try
        {
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string corePropsPath = Path.Combine(programData, "SteelSeries", "GG", "coreProps.json");
            if (!File.Exists(corePropsPath))
            {
                corePropsPath = Path.Combine(programData, "SteelSeries", "SteelSeries Engine 3", "coreProps.json");
            }
            if (!File.Exists(corePropsPath)) return false;

            string content = await File.ReadAllTextAsync(corePropsPath);
            string ggKey = "\"ggEncryptedAddress\":\"";
            int index = content.IndexOf(ggKey);
            if (index == -1) return false;
            int start = index + ggKey.Length;
            int end = content.IndexOf("\"", start);
            _ggAddress = content.Substring(start, end - start);

            string subAppsUrl = "https://" + _ggAddress + "/subApps";
            string json = await _httpClient.GetStringAsync(subAppsUrl);
            
            int sonarIdx = json.IndexOf("\"sonar\"");
            if (sonarIdx == -1) return false;
            
            string webServerAddressKey = "\"webServerAddress\":\"";
            int wsIdx = json.IndexOf(webServerAddressKey, sonarIdx);
            if (wsIdx == -1) return false;
            
            int wsStart = wsIdx + webServerAddressKey.Length;
            int wsEnd = json.IndexOf("\"", wsStart);
            string wsAddress = json.Substring(wsStart, wsEnd - wsStart);
            
            int colonIdx = wsAddress.LastIndexOf(":");
            if (colonIdx == -1) return false;
            _sonarPort = wsAddress.Substring(colonIdx + 1);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static async Task<string> MakeRequestAsync(string method, string path, string? payload = null)
    {
        await InitAsync();
        if (string.IsNullOrEmpty(_sonarPort)) throw new Exception("Sonar port not discovered");

        string url = "http://127.0.0.1:" + _sonarPort + path;
        var request = new HttpRequestMessage(new HttpMethod(method), url);

        if (payload != null)
        {
            request.Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");
        }

        var response = await _httpClient.SendAsync(request);
        return await response.Content.ReadAsStringAsync();
    }
}
