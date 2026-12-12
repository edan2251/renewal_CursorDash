using System;
using System.Numerics;
using Newtonsoft.Json.Linq;

public sealed class DashCursor
{
    public readonly string Id;
    public readonly int Price, Tail, Turn;

    private DashCursor(string id, int price, int tail, int turn)
    {
        Id = id; Price = price; Tail = tail; Turn = turn;
    }

    // HUD values are percentages of the original movement and trail.
    public static readonly DashCursor[] All = {
        new DashCursor("classic", 0, 100, 100),
        new DashCursor("stream", 600, 112, 88),
        new DashCursor("pivot", 1200, 86, 114),
        new DashCursor("crest", 1800, 122, 78)
    };

    public static DashCursor Find(string id) => Array.Find(All, cursor => cursor.Id == id);
}

public enum ProductType { Consumable, NonConsumable }
public enum PurchaseState { Success, Cancelled, Failed, AlreadyOwned, Pending }
public enum TestMode { Normal, AlwaysFail, Pending }

public sealed class DummyProduct
{
    public readonly string id, title, price;
    public readonly ProductType type;
    public readonly int coins;
    public DummyProduct(string id, string title, string price, ProductType type, int coins)
    {
        this.id = id; this.title = title; this.price = price; this.type = type; this.coins = coins;
    }
}

public sealed class PurchaseResult
{
    public PurchaseState state;
    public string productId, transactionId = "";
    public string message => state == PurchaseState.Success ? "구매 완료" : state == PurchaseState.Pending ? "승인 대기 중" :
        state == PurchaseState.Cancelled ? "취소" : state == PurchaseState.AlreadyOwned ? "이미 보유" : "결제 실패";
}

[UnityEngine.Scripting.Preserve]
internal sealed class WalletEntry
{
    public string id, kind, item;
    public long delta, due;
    internal bool IsPurchase => kind == "purchase";
    internal bool IsReward => kind == "round" || kind == "bonus";

    internal static WalletEntry Round(string run, long points, bool bonus) => new WalletEntry {
        id = (bonus ? "a" : "r") + run, kind = bonus ? "bonus" : "round", item = run, delta = points
    };

    internal static WalletEntry Purchase(DummyProduct product, long due) => new WalletEntry {
        id = "p" + Guid.NewGuid().ToString("N"), kind = "purchase", item = product.id, delta = product.coins, due = due
    };

    internal static WalletEntry Unlock(DashCursor cursor) => new WalletEntry {
        id = "u" + Guid.NewGuid().ToString("N"), kind = "unlock", item = cursor.Id, delta = -cursor.Price
    };
    internal static WalletEntry Spend(int amount) => new WalletEntry {
        id = "s" + Guid.NewGuid().ToString("N"), kind = "spend", item = "coins", delta = -amount
    };

    internal JObject Changes(string uid)
    {
        string wallet = "wallets/" + uid + "/";
        var changes = new JObject {
            [wallet + "coins"] = new JObject { [".sv"] = new JObject { ["increment"] = delta } },
            [wallet + "last"] = id,
            ["walletEvents/" + uid + "/" + id] = new JObject { ["kind"] = kind, ["item"] = item, ["delta"] = delta }
        };
        if (IsPurchase)
        {
            changes["purchases/" + uid + "/" + id] = new JObject { ["product"] = item, ["time"] = new JObject { [".sv"] = "timestamp" } };
            if (item == DummyIAP.NoAdsId) changes[wallet + "noAds"] = true;
        }
        if (kind == "unlock") changes[wallet + "cursors/" + item] = true;
        return changes;
    }

    internal bool Matches(JObject receipt) => (string)receipt?["kind"] == kind && (string)receipt?["item"] == item && (long?)receipt?["delta"] == delta;
    internal static bool TryPoints(BigInteger score, out long value)
    {
        value = 0;
        if (score <= 0 || score > CursorDashGuestSession.MaxOnlineScore) return false;
        value = (long)score;
        return true;
    }
}

// Course DummyIAP contract. Firebase authentication and the durable transaction queue
// belong to the existing account session. The menu supplies the game's confirmation UI.
public static class DummyIAP
{
    public static Action OnChanged;
    internal static Action<DummyProduct, Action<PurchaseResult>> ShowConfirmation;
    public const string PackId = "cursor_1200", NoAdsId = "no_ads";
    // Cursor bundles: a larger bundle gives more cursors per won. Server rules accept exactly these ids and amounts.
    private static readonly DummyProduct[] bundles = {
        new DummyProduct(PackId, "커서 1,200", "1,500원", ProductType.Consumable, 1200),
        new DummyProduct("cursor_2600", "커서 2,600", "3,000원", ProductType.Consumable, 2600),
        new DummyProduct("cursor_6800", "커서 6,800", "7,500원", ProductType.Consumable, 6800),
        new DummyProduct("cursor_14400", "커서 14,400", "15,000원", ProductType.Consumable, 14400)
    };
    private static readonly DummyProduct noAds = new DummyProduct(NoAdsId, "전면 광고 제거", "2,900원", ProductType.NonConsumable, 0);
    public static System.Collections.Generic.IReadOnlyList<DummyProduct> Bundles => bundles;
    public static DummyProduct GetProduct(string id) => id == NoAdsId ? noAds : Array.Find(bundles, product => product.id == id);
    /// <summary>Extra cursors per won over the smallest bundle, in whole percent (2,600 for 3,000원 → 8).</summary>
    public static int BonusPercent(DummyProduct product)
    {
        var first = bundles[0];
        int won = Won(product), baseWon = Won(first);
        if (product == null || product == first || product.coins <= 0 || won <= 0 || baseWon <= 0) return 0;
        return UnityEngine.Mathf.RoundToInt((float)product.coins / won / ((float)first.coins / baseWon) * 100f - 100f);
    }
    /// <summary>Whole won in a price label such as "3,000원".</summary>
    public static int Won(DummyProduct product)
    {
        int value = 0;
        foreach (char c in product?.price ?? "") if (c >= '0' && c <= '9') value = value * 10 + (c - '0');
        return value;
    }
    public static long Coins => CursorDashGuestSession.Instance?.ShopCoins ?? 0;
    public static bool IsReady => CursorDashGuestSession.Instance?.ShopReady == true;
    public static bool IsOwned(string id) => id == NoAdsId && CursorDashGuestSession.Instance?.ShopNoAds == true;

    public static void Init(string uid, string idToken, Action onReady) =>
        CursorDashGuestSession.Instance?.InitializeWallet(uid, idToken, onReady);

    public static void Buy(string id, Action<PurchaseResult> done)
    {
        var product = GetProduct(id);
        if (id == NoAdsId && CursorDashGuestSession.Instance is CursorDashGuestSession account && !account.DeviceTesting && account.CheckingLegacyNoAds)
        { done?.Invoke(new PurchaseResult { state = PurchaseState.Pending, productId = id }); return; }
        if (IsOwned(id)) { done?.Invoke(new PurchaseResult { state = PurchaseState.AlreadyOwned, productId = id }); return; }
        if (product == null || !IsReady || ShowConfirmation == null)
        { done?.Invoke(new PurchaseResult { state = PurchaseState.Failed, productId = id }); return; }
        ShowConfirmation(product, done);
    }

    public static void Spend(int amount, Action<bool> done)
    {
        var account = CursorDashGuestSession.Instance;
        if (amount <= 0 || !IsReady || Coins < amount) { done?.Invoke(false); return; }
        account.SubmitShop(WalletEntry.Spend(amount), done);
    }

    internal static void CompletePurchase(string id, TestMode mode, bool confirmed, Action<PurchaseResult> done)
    {
        var session = CursorDashGuestSession.Instance;
        var product = GetProduct(id);
        if (!confirmed) { done?.Invoke(new PurchaseResult { state = PurchaseState.Cancelled, productId = id }); return; }
        if (session == null || !session.ShopReady || product == null || mode == TestMode.AlwaysFail)
        { done?.Invoke(new PurchaseResult { state = PurchaseState.Failed, productId = id }); return; }
        if (IsOwned(id))
        { done?.Invoke(new PurchaseResult { state = PurchaseState.AlreadyOwned, productId = id }); return; }

        bool pending = mode == TestMode.Pending;
        var entry = WalletEntry.Purchase(product, DateTimeOffset.UtcNow.ToUnixTimeSeconds() + (pending ? 5 : 0));
        if (pending)
        {
            bool queued = session.SubmitShop(entry, null);
            done?.Invoke(new PurchaseResult { state = queued ? PurchaseState.Pending : PurchaseState.Failed, productId = id, transactionId = entry.id });
        }
        else session.SubmitShop(entry, ok => done?.Invoke(new PurchaseResult {
            state = ok ? PurchaseState.Success : IsOwned(id) ? PurchaseState.AlreadyOwned : PurchaseState.Failed,
            productId = id, transactionId = entry.id
        }));
    }
}
