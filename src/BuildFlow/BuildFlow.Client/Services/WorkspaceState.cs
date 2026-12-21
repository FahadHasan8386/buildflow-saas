using Blazored.LocalStorage;
using BuildFlow.Shared.Response;

namespace BuildFlow.Client.Services
{
    public class WorkspaceState
    {
        private readonly ILocalStorageService _localStorage;
        public TenantResponse? CurrentTenant { get; private set; }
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

            CurrentTenant = UserTenants.FirstOrDefault(t => t.Id == savedTenantId) ?? UserTenants.FirstOrDefault();

            if(CurrentTenant is not null)
            {
                await _localStorage.SetItemAsync("activeTenantId", CurrentTenant.Id);
            }
            NotifyStateChanged();
        }

        public async Task SelectTenantAsync(TenantResponse tenant)
        {
            CurrentTenant = tenant;
            if (CurrentTenant is not null)
            {
                await _localStorage.SetItemAsync("activeTenantId", CurrentTenant.Id);
            }
            NotifyStateChanged();
        }

        public void Clear()
        {
            CurrentTenant = null;
            UserTenants.Clear();
            NotifyStateChanged();
        }

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
    
}
