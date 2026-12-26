using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;

namespace LarpillaCloud
{
    /// <summary>What the backend remembers about an account. Players cannot read or write any of it.</summary>
    public sealed class Account
    {
        public byte Rights { get; set; } public uint Unlocks { get; set; } = 1; public uint BannedUntil { get; set; }
        public string FriendCode { get; set; } = ""; public long LastEarned { get; set; } public long ReportDay { get; set; } public int ReportsToday { get; set; }
    }
    public sealed class Card { public string Player { get; set; } = ""; public string Name { get; set; } = ""; public string Room { get; set; } = ""; public long At { get; set; } public string[] Friends { get; set; } = System.Array.Empty<string>(); }
    public sealed class ReportFile { public int Count { get; set; } public Dictionary<string, int> Reasons { get; set; } = new(); public List<string> By { get; set; } = new(); public long Last { get; set; } }

    /// <summary>Private Cloud Save, reached with the module's own service token.</summary>
    public sealed class Store
    {
        readonly IExecutionContext c; readonly IGameApiClient api;
        public Store(IExecutionContext c, IGameApiClient api) { this.c = c; this.api = api; }

        static T? Read<T>(GetItemsResponse r) where T : class { var v = r.Results.FirstOrDefault()?.Value; return v == null ? null : JsonSerializer.Deserialize<T>(v.ToString()!); }
        public async Task<Account> AccountOf(string player) => Read<Account>((await api.CloudSaveData.GetPrivateItemsAsync(c, c.ServiceToken, c.ProjectId, player, new List<string> { "account" })).Data) ?? new Account();
        public Task Save(string player, Account a) => api.CloudSaveData.SetPrivateItemAsync(c, c.ServiceToken, c.ProjectId, player, new SetItemBody("account", JsonSerializer.Serialize(a)));
        public async Task<T?> Shared<T>(string id, string key) where T : class => Read<T>((await api.CloudSaveData.GetPrivateCustomItemsAsync(c, c.ServiceToken, c.ProjectId, id, new List<string> { key })).Data);
        public Task Share<T>(string id, string key, T value) => api.CloudSaveData.SetPrivateCustomItemAsync(c, c.ServiceToken, c.ProjectId, id, new SetItemBody(key, JsonSerializer.Serialize(value)));
        public async Task<string> SigningKey() => (await api.SecretManager.GetSecret(c, "LARP_PASS_KEY")).Value;
    }
}
