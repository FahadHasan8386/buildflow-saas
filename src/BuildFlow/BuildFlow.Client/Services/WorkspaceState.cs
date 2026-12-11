using Blazored.LocalStorage;
using BuildFlow.Shared.Response;

namespace BuildFlow.Client.Services
{
    public class WorkspaceState
    {
        private readonly ILocalStorageService _localStorage;
        public TenantResponse? CurrentTanant { get; private set; }
        public List<TenantResponse> UserTenants { get; private set; } = new List<TenantResponse>();

        public event Action? OnChange;

        public WorkspaceState(ILocalStorageService localStorage)
        {
            _localStorage = localStorage;
        }

        public async Task SetTenantAsync(IEnumerable<TenantResponse> tenants)
        {
            UserTenants = tenants.ToList();
            var savedTenantId = await _localStorage.GetItemAsync<long?>("CurrentTenantId");

            CurrentTanant = UserTenants.FirstOrDefault(t => t.Id == savedTenantId) ?? UserTenants.FirstOrDefault();

            if(CurrentTanant is not null)
            {
                await _localStorage.SetItemAsync("activeTenantId", CurrentTanant.Id);
            }
            NotifyStateChanged();
        }

        public async Task SeloctTenantAsync(TenantResponse tenant)
        {
            CurrentTanant = tenant;
            if (CurrentTanant is not null)
            {
                await _localStorage.SetItemAsync("activeTenantId", CurrentTanant.Id);
            }
            NotifyStateChanged();
        }

        public void Clear()
        {
            CurrentTanant = null;
            UserTenants.Clear();
            NotifyStateChanged();
        }

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
    
}
