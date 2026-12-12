using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

// A separate course checkout for this device. It never creates Firebase receipts.
[UnityEngine.Scripting.Preserve]
internal sealed class CursorDashDeviceShop
{
    private const string Key = "CursorDash.IAP.device-test.v1";
    [UnityEngine.Scripting.Preserve]
    internal sealed class Save
    {
        public long coins;
        public bool noAds;
        public string equipped = "classic";
        public List<string> owned = new List<string>();
        public List<WalletEntry> waiting = new List<WalletEntry>();
    }

    private Save state;
    private readonly Func<Save, bool> write;
    internal long Coins => state.coins;
    internal string Equipped => state.equipped;
    internal bool NoAds => state.noAds;
    internal bool HasCursor(string id) => id == "classic" || state.owned.Contains(id);
    internal bool HasPending(string product) => state.waiting.Any(e => e.item == product);

    internal CursorDashDeviceShop(Save initial, Func<Save, bool> persist)
    {
        state = initial ?? new Save();
        state.owned = state.owned ?? new List<string>();
        state.waiting = state.waiting ?? new List<WalletEntry>();
        state.waiting.RemoveAll(e => e == null || !e.IsPurchase || DummyIAP.GetProduct(e.item) == null);
        if (!HasCursor(state.equipped) || DashCursor.Find(state.equipped) == null) state.equipped = "classic";
        write = persist;
    }

    internal static CursorDashDeviceShop Open()
    {
        Save saved = null;
        try { saved = JsonConvert.DeserializeObject<Save>(PlayerPrefs.GetString(Key, "{}")); }
        catch (JsonException) { /* An interrupted or old test save can be recreated. */ }
        return new CursorDashDeviceShop(saved, next => {
            try { PlayerPrefs.SetString(Key, JsonConvert.SerializeObject(next)); PlayerPrefs.Save(); return true; }
            catch (PlayerPrefsException) { return false; }
        });
    }

    /// <summary>Forget the device test wallet: no coins, no ad removal, only the first cursor, no waiting purchases.</summary>
    internal static CursorDashDeviceShop Reset()
    {
        try { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
        catch (PlayerPrefsException) { /* The next write recreates it. */ }
        return Open();
    }

    private Save Copy() => new Save { coins = state.coins, noAds = state.noAds, equipped = state.equipped,
        owned = new List<string>(state.owned), waiting = new List<WalletEntry>(state.waiting) };
    private bool Commit(Save next)
    {
        if (!write(next)) return false;
        state = next;
        return true;
    }

    internal bool Equip(string id)
    {
        if (!HasCursor(id)) return false;
        if (id == Equipped) return true;
        var next = Copy(); next.equipped = id;
        return Commit(next);
    }

    internal bool Apply(WalletEntry entry, long now)
    {
        var next = Copy();
        if (entry.IsPurchase)
        {
            var product = DummyIAP.GetProduct(entry.item);
            if (product == null || HasPending(entry.item) || product.id == DummyIAP.NoAdsId && next.noAds) return false;
            if (entry.due > now) next.waiting.Add(entry);
            else if (!Grant(next, product)) return false;
        }
        else if (entry.kind == "unlock")
        {
            var cursor = DashCursor.Find(entry.item);
            if (cursor == null || HasCursor(cursor.Id) || next.coins < cursor.Price) return false;
            next.coins -= cursor.Price; next.owned.Add(cursor.Id);
        }
        else if (entry.kind == "spend" && entry.delta < 0 && entry.delta >= -next.coins) next.coins += entry.delta;
        else return false;
        return Commit(next);
    }

    internal string SettleDue(long now)
    {
        if (state.waiting.Count == 0) return null;
        var entry = state.waiting.Find(e => e.due <= now);
        if (entry == null) return null;
        var next = Copy();
        var product = DummyIAP.GetProduct(entry.item);
        bool granted = product != null && Grant(next, product);
        next.waiting.Remove(entry);
        return Commit(next) ? (granted ? "ok:" : "failed:") + entry.id : null;
    }

    private static bool Grant(Save next, DummyProduct product)
    {
        if (product.id == DummyIAP.NoAdsId) next.noAds = true;
        if (next.coins > CursorDashGuestSession.MaxOnlineScore - product.coins) return false;
        next.coins += product.coins;
        return true;
    }
}

public sealed partial class CursorDashGuestSession
{
    private CursorDashDeviceShop deviceShop;
    public bool DeviceTesting => deviceShop != null;
    internal bool ShopReady => DeviceTesting || WalletReady;
    internal long ShopCoins => deviceShop?.Coins ?? WalletCoins;
    internal bool ShopNoAds => deviceShop?.NoAds ?? OwnsNoAds;
    internal string ShopEquipped => deviceShop?.Equipped ?? EquippedCursor;
    internal string ShopOwner => DeviceTesting ? "device-test" : AdOwner;
    internal bool ShopHasCursor(string id) => deviceShop?.HasCursor(id) ?? HasCursor(id);
    internal bool ShopPendingProduct(string id) => deviceShop?.HasPending(id) ?? HasPendingProduct(id);
    internal bool ShopPendingUnlock(string id) => !DeviceTesting && HasPendingUnlock(id);

    internal void SetDeviceTesting(bool enabled)
    {
        if (DeviceTesting == enabled) return;
        deviceShop = enabled ? CursorDashDeviceShop.Open() : null;
        LastWalletEvent = null;
        NotifyWallet();
    }

    internal void ResetDeviceTesting()
    {
        if (!DeviceTesting) return;
        deviceShop = CursorDashDeviceShop.Reset();
        LastWalletEvent = null;
        NotifyWallet();
    }

    internal bool EquipShopCursor(string id)
    {
        if (!DeviceTesting) return EquipCursor(id);
        bool equipped = deviceShop.Equip(id);
        if (equipped) NotifyWallet();
        return equipped;
    }

    internal bool UnlockShopCursor(DashCursor cursor, Action<bool> done)
    {
        if (!DeviceTesting) return UnlockCursor(cursor, done);
        return SubmitShop(WalletEntry.Unlock(cursor), done);
    }

    internal bool SubmitShop(WalletEntry entry, Action<bool> done)
    {
        if (!DeviceTesting) return EnqueueWallet(entry, done);
        bool applied = deviceShop.Apply(entry, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        done?.Invoke(applied);
        NotifyWallet();
        return applied;
    }

    private void TickDeviceShop()
    {
        if (deviceShop == null) return;
        string result = deviceShop.SettleDue(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        if (result == null) return;
        LastWalletEvent = result;
        NotifyWallet();
    }
}
