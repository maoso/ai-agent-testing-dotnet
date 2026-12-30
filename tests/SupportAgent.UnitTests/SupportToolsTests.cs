using AwesomeAssertions;
using NUnit.Framework;
using SupportAgent.Data;
using SupportAgent.Tools;
using SupportAgent.UnitTests.TestSupport;

namespace SupportAgent.UnitTests;

/// <summary>
/// Deterministic tests for the support tools. A fixed clock is injected so the
/// 30-day refund window does not depend on when the tests run.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SupportToolsTests
{
    private static readonly DateTimeOffset FixedNow =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static SupportTools CreateTools() =>
        new(SupportData.Load(), new FixedTimeProvider(FixedNow));

    [Test]
    public void SupportData_Load_LoadsSyntheticOrdersAndPolicies()
    {
        var data = SupportData.Load();

        data.Orders.Should().HaveCount(5);
        data.Policies.Count.Should().Be(3);
        data.Policies.Keys.Should().Contain("shipping");
        data.Policies.Keys.Should().Contain("returns");
        data.Policies.Keys.Should().Contain("warranty");
    }

    [Test]
    public void GetOrderStatus_WithValidOrder_ReturnsOrderDetails()
    {
        var result = CreateTools().GetOrderStatus("ORD-1001");

        result.Should().Contain("ORD-1001");
        result.Should().Contain("Alice Johnson");
        result.Should().Contain("Wireless Headphones");
        result.Should().Contain("Delivered");
        result.Should().Contain("€129.99");
    }

    [Test]
    public void GetOrderStatus_WithUnknownOrder_ReturnsNotFoundMessage()
    {
        var result = CreateTools().GetOrderStatus("ORD-9999");

        result.Should().Contain("No order found");
        result.Should().Contain("ORD-9999");
    }

    [Test]
    public void GetOrderStatus_IsCaseInsensitive()
    {
        var result = CreateTools().GetOrderStatus("ord-1001");

        result.Should().Contain("ORD-1001");
        result.Should().Contain("Alice Johnson");
    }

    [Test]
    public void CheckRefundEligibility_ForDeliveredPhysicalItemWithinWindow_IsEligible()
    {
        var result = CreateTools().CheckRefundEligibility("ORD-1001");

        result.Should().Contain("is eligible for a refund");
        result.Should().NotContain("not eligible");
        result.Should().Contain("12 days ago");
        result.Should().Contain("within the 30-day return window");
    }

    [Test]
    public void CheckRefundEligibility_ForDeliveredItemOutsideWindow_IsNotEligible()
    {
        var result = CreateTools().CheckRefundEligibility("ORD-1002");

        result.Should().Contain("is not eligible for a refund");
        result.Should().Contain("76 days ago");
        result.Should().Contain("outside the 30-day return window");
    }

    [Test]
    public void CheckRefundEligibility_ForDigitalItem_IsNotEligible()
    {
        var result = CreateTools().CheckRefundEligibility("ORD-1003");

        result.Should().Contain("is not eligible for a refund");
        result.Should().Contain("Digital goods");
        result.Should().Contain("C# in Depth (e-book)");
    }

    [Test]
    public void CheckRefundEligibility_ForCancelledOrder_IsNotEligible()
    {
        var result = CreateTools().CheckRefundEligibility("ORD-1004");

        result.Should().Contain("is not eligible for a refund");
        result.Should().Contain("because the order was cancelled");
    }

    [Test]
    public void CheckRefundEligibility_ForInTransitOrder_IsNotEligibleYet()
    {
        var result = CreateTools().CheckRefundEligibility("ORD-1005");

        result.Should().Contain("is not eligible for a refund yet");
        result.Should().Contain("In transit");
    }

    [TestCase("shipping", "3–5 business days")]
    [TestCase("How much does express delivery cost?", "1–2 business days")]
    [TestCase("refund", "30 days of delivery")]
    [TestCase("warranty", "12-month warranty")]
    public void SearchPolicies_WithKnownTopic_ReturnsMatchingPolicy(
        string topic,
        string expectedPolicyText)
    {
        var result = CreateTools().SearchPolicies(topic);

        result.Should().Contain(expectedPolicyText);
    }

    [Test]
    public void SearchPolicies_WithUnknownTopic_ListsAvailableTopics()
    {
        var result = CreateTools().SearchPolicies("pet insurance");

        result.Should().Contain("No policy found");
        result.Should().Contain("shipping");
        result.Should().Contain("returns/refunds");
        result.Should().Contain("warranty");
    }

    [Test]
    public void SearchPolicies_WithBlankTopic_AsksForATopic()
    {
        var result = CreateTools().SearchPolicies("  ");

        result.Should().Contain("Please provide a policy topic");
    }
}
