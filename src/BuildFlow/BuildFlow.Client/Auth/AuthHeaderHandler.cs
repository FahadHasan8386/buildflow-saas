using Blazored.LocalStorage;
using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BuildFlow.Client.Auth
{
    public class AuthHeaderHandler : DelegatingHandler
    {
        private readonly ILocalStorageService _localStorage;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly CustomAuthStateProvider _authStateProvider;
        private bool _isRefreshing;

        public AuthHeaderHandler(
            ILocalStorageService localStorage,
            IHttpClientFactory httpClientFactory,
            CustomAuthStateProvider authStateProvider)
        {
            _localStorage = localStorage;
            _httpClientFactory = httpClientFactory;
            _authStateProvider = authStateProvider;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = await _localStorage.GetItemAsStringAsync("accessToken", cancellationToken);
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim('"'));
            }

            var response = await base.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.Unauthorized && !_isRefreshing)
            {
                _isRefreshing = true;
                try
                {
                    var refreshToken = await _localStorage.GetItemAsStringAsync("refreshToken", cancellationToken);
                    if (!string.IsNullOrWhiteSpace(refreshToken))
                    {
                        var publicClient = _httpClientFactory.CreateClient("PublicApi");
                        var refreshResponse = await publicClient.PostAsJsonAsync(
                            "api/auth/refresh-token",
                            new RefreshTokenDto { RefreshToken = refreshToken.Trim('"') },
                            cancellationToken);

                        if (refreshResponse.IsSuccessStatusCode)
                        {
                            var apiResult = await refreshResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(cancellationToken);
                            if (apiResult?.Success == true && apiResult.Data is not null)
                            {
                                await _localStorage.SetItemAsStringAsync("accessToken", apiResult.Data.AccessToken, cancellationToken);
                                await _localStorage.SetItemAsStringAsync("refreshToken", apiResult.Data.RefreshToken, cancellationToken);
                                _authStateProvider.NotifyUserAuthentication(apiResult.Data.AccessToken);

                                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiResult.Data.AccessToken);
                                response.Dispose();
                                return await base.SendAsync(request, cancellationToken);
                            }
                        }
                    }

                    await _authStateProvider.ClearAuthStorageAsync();
                }
                finally
                {
                    _isRefreshing = false;
                }
            }

            return response;
        }
    }
}
