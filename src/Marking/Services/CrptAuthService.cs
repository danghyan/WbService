using Marking.Interfaces;
using Marking.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Marking.Services
{
    public class CrptAuthService : ICrptAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly CrptCredentials _creds;

        public CrptAuthService(HttpClient httpClient, CrptCredentials creds)
        {
            _httpClient = httpClient;
            _httpClient.BaseAddress = new Uri("https://ismp.crpt.ru");
            _creds = creds;
        }

        public async Task<string> GetAccessTokenAsync()
        {
            var key = await GetChallengeKeyAsync();
            var signedKey = SignChallenge(Convert.FromBase64String(key));
            return await RequestTokenAsync(signedKey);
        }

        private async Task<string> GetChallengeKeyAsync()
        {
            var payload = new
            {
                client_id = _creds.ClientId,
                client_secret = _creds.ClientSecret
            };

            var response = await _httpClient.PostAsync(
                "/api/v3/auth/cert/key",
                new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            );

            response.EnsureSuccessStatusCode();

            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            return json.RootElement.GetProperty("data").GetProperty("key").GetString()!;
        }

        private async Task<string> RequestTokenAsync(byte[] signature)
        {
            var payload = new
            {
                client_id = _creds.ClientId,
                client_secret = _creds.ClientSecret
            };

            var request = new HttpRequestMessage(HttpMethod.Post, "/api/v3/auth/cert/token")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };

            request.Headers.Add("Signature", Convert.ToBase64String(signature));

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            return json.RootElement.GetProperty("token").GetString()!;
        }

        private byte[] SignChallenge(byte[] dataToSign)
        {
            var certificate = new X509Certificate2(_creds.CertPath, _creds.CertPassword, X509KeyStorageFlags.Exportable);

            var contentInfo = new ContentInfo(dataToSign);
            var cms = new SignedCms(contentInfo, detached: true);
            var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, certificate);

            cms.ComputeSignature(signer);
            return cms.Encode();
        }
    }
}
