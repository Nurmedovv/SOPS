extern alias Shop;

namespace Lab3.Tests;

/// <summary>
/// Юнит-тесты проверки токена и интервала оплаты (ядро модели доступа СОА).
/// </summary>
public class TokenAccessTests
{
    private static Shop::AccessStore NewStore() => new();

    [Fact]
    public void ValidToken_WithinPeriod_AllowsAccess()
    {
        var store = NewStore();
        var token = Guid.NewGuid().ToString("N");
        store.Grant(token, "ООО Тест", "catalog.view",
            DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddHours(1));

        var result = store.Check(token, "catalog.view");
        Assert.True(result.Allowed);
        Assert.Equal(200, result.StatusCode);
        Assert.Null(result.Error);
    }

    [Fact]
    public void MissingToken_Returns402()
    {
        var result = NewStore().Check(null, "catalog.view");
        Assert.False(result.Allowed);
        Assert.Equal(402, result.StatusCode);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void UnknownToken_Returns402()
    {
        var result = NewStore().Check("deadbeef", "catalog.view");
        Assert.False(result.Allowed);
        Assert.Equal(402, result.StatusCode);
    }

    [Fact]
    public void TokenForOtherMethod_Returns402()
    {
        var store = NewStore();
        var token = Guid.NewGuid().ToString("N");
        store.Grant(token, "ООО Тест", "catalog.view",
            DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddHours(1));

        var result = store.Check(token, "catalog.edit");
        Assert.False(result.Allowed);
        Assert.Equal(402, result.StatusCode);
    }

    [Fact]
    public void ExpiredPeriod_Returns402()
    {
        var store = NewStore();
        var token = Guid.NewGuid().ToString("N");
        store.Grant(token, "ООО Тест", "catalog.view",
            DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1));

        var result = store.Check(token, "catalog.view");
        Assert.False(result.Allowed);
        Assert.Equal(402, result.StatusCode);
    }

    [Fact]
    public void NotYetStartedPeriod_Returns402()
    {
        var store = NewStore();
        var token = Guid.NewGuid().ToString("N");
        store.Grant(token, "ООО Тест", "catalog.view",
            DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddHours(2));

        var result = store.Check(token, "catalog.view");
        Assert.False(result.Allowed);
        Assert.Equal(402, result.StatusCode);
    }

    [Fact]
    public void TwoTokens_DoNotInterfere()
    {
        var store = NewStore();
        var t1 = Guid.NewGuid().ToString("N");
        var t2 = Guid.NewGuid().ToString("N");
        store.Grant(t1, "Фирма 1", "catalog.view", DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1));
        store.Grant(t2, "Фирма 2", "catalog.edit", DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1));

        Assert.True(store.Check(t1, "catalog.view").Allowed);
        Assert.False(store.Check(t1, "catalog.edit").Allowed);
        Assert.True(store.Check(t2, "catalog.edit").Allowed);
        Assert.False(store.Check(t2, "catalog.view").Allowed);
    }

    [Fact]
    public void LocalDateTime_IsConvertedToUtc_BeforeCompare()
    {
        var store = NewStore();
        var token = Guid.NewGuid().ToString("N");
        store.Grant(token, "Тест", "catalog.view",
            DateTime.Now.AddMinutes(-1), DateTime.Now.AddHours(1));

        Assert.True(store.Check(token, "catalog.view").Allowed);
    }
}
