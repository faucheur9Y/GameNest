using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

namespace Nexus
{
    public class SteamGridDBService
    {
        private readonly HttpClient _httpClient = new HttpClient();

        public SteamGridDBService(string apiKey)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);
        }

        public async Task<string?> DownloadCoverAsync(string gameName)
        {
            try
            {
                string searchUrl =
                    "https://www.steamgriddb.com/api/v2/search/autocomplete/"
                    + Uri.EscapeDataString(gameName);

                string searchJson = await _httpClient.GetStringAsync(searchUrl);

                using JsonDocument searchDoc = JsonDocument.Parse(searchJson);

                var games = searchDoc.RootElement.GetProperty("data");

                if (games.GetArrayLength() == 0)
                    return null;

                int gameId = games[0].GetProperty("id").GetInt32();

                string gridsUrl =
                    $"https://www.steamgriddb.com/api/v2/grids/game/{gameId}?dimensions=600x900";

                string gridsJson = await _httpClient.GetStringAsync(gridsUrl);

                using JsonDocument gridsDoc = JsonDocument.Parse(gridsJson);

                var grids = gridsDoc.RootElement.GetProperty("data");

                if (grids.GetArrayLength() == 0)
                    return null;

                string imageUrl = grids[0].GetProperty("url").GetString()!;

                byte[] imageBytes = await _httpClient.GetByteArrayAsync(imageUrl);

                string safeName = string.Join("_", gameName.Split(Path.GetInvalidFileNameChars()));

                return await SteamLibraryScanner.SaveCoverAsync(imageBytes, safeName);
            }
            catch
            {
                return null;
            }
        }
    }
}