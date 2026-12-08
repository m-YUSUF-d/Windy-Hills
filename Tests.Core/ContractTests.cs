using NUnit.Framework;
using WindyHills.Core;

namespace Tests.Core;

public class ContractTests
{
    [Test]
    public void AIAction_HasExpectedActionCount()
    {
        var actions = System.Enum.GetValues(typeof(AIAction));
        Assert.That(actions.Length, Is.EqualTo(6));
    }
}