using System.Text;

namespace Prawnwire.Tests;

/// <summary>Every webhook signature vector of cases.json, with the payload as text and as bytes.</summary>
[TestCaseOrderer("Prawnwire.Tests.GuardLast", "Prawnwire.Tests")]
public sealed class WebhookTests(ExecutionLog log) : IClassFixture<ExecutionLog>
{
    public static TheoryData<string> VectorIds => CasesFile.Ids(CasesFile.Webhooks);

    [Theory]
    [MemberData(nameof(VectorIds))]
    public void Vector(string id)
    {
        log.Ran(id);
        var vector = CasesFile.Webhooks.Single(entry => entry.GetProperty("id").GetString() == id);
        var payload = vector.GetProperty("payload").GetString()!;
        var header = vector.GetProperty("header").GetString();
        var secret = vector.GetProperty("secret").GetString();
        var tolerance = vector.GetProperty("toleranceSeconds").GetInt32();
        var now = vector.GetProperty("now").GetInt64();
        var valid = vector.GetProperty("valid").GetBoolean();

        Assert.Equal(valid, PrawnwireWebhook.VerifySignature(payload, header, secret, tolerance, now));
        Assert.Equal(valid, PrawnwireWebhook.VerifySignature(Encoding.UTF8.GetBytes(payload), header, secret, tolerance, now));
    }

    [Fact]
    public void MissingInputIsFalseAndDoesNotThrow()
    {
        Assert.False(PrawnwireWebhook.VerifySignature((string?)null, "t=1,v1=00", "whsec_x"));
        Assert.False(PrawnwireWebhook.VerifySignature("{}", null, "whsec_x"));
        Assert.False(PrawnwireWebhook.VerifySignature("{}", "t=1,v1=00", null));
        Assert.False(PrawnwireWebhook.VerifySignature("{}", "t=99999999999999999999,v1=00", "whsec_x"));
    }

    [Fact]
    public void ZzEveryVectorRan() => Assert.Equal(CasesFile.Webhooks.Count, log.Count);
}
