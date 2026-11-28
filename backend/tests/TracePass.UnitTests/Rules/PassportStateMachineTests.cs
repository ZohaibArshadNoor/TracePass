using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;
using TracePass.Domain.Rules;

namespace TracePass.UnitTests.Rules;

public class PassportStateMachineTests
{
    [Theory]
    [InlineData(PassportStatus.Draft, PassportStatus.Submitted, true)]
    [InlineData(PassportStatus.Submitted, PassportStatus.UnderReview, true)]
    [InlineData(PassportStatus.UnderReview, PassportStatus.Approved, true)]
    [InlineData(PassportStatus.UnderReview, PassportStatus.CorrectionsRequested, true)]
    [InlineData(PassportStatus.UnderReview, PassportStatus.Draft, true)]
    [InlineData(PassportStatus.CorrectionsRequested, PassportStatus.Submitted, true)]
    [InlineData(PassportStatus.Approved, PassportStatus.Published, true)]
    [InlineData(PassportStatus.Published, PassportStatus.Archived, true)]
    [InlineData(PassportStatus.Draft, PassportStatus.Approved, false)]
    [InlineData(PassportStatus.Draft, PassportStatus.Published, false)]
    [InlineData(PassportStatus.Submitted, PassportStatus.Published, false)]
    [InlineData(PassportStatus.Archived, PassportStatus.Draft, false)]
    public void CanTransition_MatchesSpecification(
        PassportStatus from,
        PassportStatus to,
        bool expected)
    {
        var actual = PassportStateMachine.CanTransition(from, to);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void EnsureValidTransition_ThrowsDomainRuleException_WhenInvalid()
    {
        var ex = Assert.Throws<DomainRuleException>(() =>
            PassportStateMachine.EnsureValidTransition(PassportStatus.Draft, PassportStatus.Published));

        Assert.Equal("INVALID_PASSPORT_TRANSITION", ex.Code);
    }

    [Fact]
    public void EnsureCanPublish_BlocksUnapprovedOrNonCompliantPassports()
    {
        Assert.Throws<DomainRuleException>(() =>
            PassportStateMachine.EnsureCanPublish(PassportStatus.Draft, ComplianceStatus.Compliant));

        var ex = Assert.Throws<DomainRuleException>(() =>
            PassportStateMachine.EnsureCanPublish(PassportStatus.Approved, ComplianceStatus.NonCompliant));

        Assert.Equal("PUBLISH_REQUIRES_COMPLIANCE", ex.Code);
    }

    [Fact]
    public void EnsureCanPublish_Succeeds_WhenApprovedAndCompliant()
    {
        PassportStateMachine.EnsureCanPublish(PassportStatus.Approved, ComplianceStatus.Compliant);
        PassportStateMachine.EnsureCanPublish(PassportStatus.Approved, ComplianceStatus.Warning);
    }
}
