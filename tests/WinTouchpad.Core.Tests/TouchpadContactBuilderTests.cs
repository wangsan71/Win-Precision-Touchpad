using WinTouchpad.Core.Contacts;
using Xunit;

namespace WinTouchpad.Core.Tests;

public class TouchpadContactBuilderTests
{
    [Fact]
    public void TryCreate_RequiresIdCoordinatesAndTipSwitch()
    {
        var builder = new TouchpadContactBuilder { ContactId = 1, X = 10, Y = 20 };
        Assert.True(builder.TryCreate(out var contact));
        Assert.Equal(new TouchpadContact(1, 10, 20), contact);
    }

    [Fact]
    public void TryCreate_RejectsLiftedFinger()
    {
        // A released contact keeps its slot data but Tip Switch = 0.
        var builder = new TouchpadContactBuilder { ContactId = 2, X = 30, Y = 40, TipSwitch = false };
        Assert.False(builder.TryCreate(out _));
    }

    [Fact]
    public void TryCreate_RequiresCompleteSlot()
    {
        Assert.False(new TouchpadContactBuilder { X = 1, Y = 2 }.TryCreate(out _));
        Assert.False(new TouchpadContactBuilder { ContactId = 1, Y = 2 }.TryCreate(out _));
        Assert.False(new TouchpadContactBuilder { ContactId = 1, X = 2 }.TryCreate(out _));
    }

    [Fact]
    public void Clear_ResetsTipSwitchForTheNextSlot()
    {
        var builder = new TouchpadContactBuilder { ContactId = 1, X = 1, Y = 1, TipSwitch = false };
        builder.Clear();

        builder.ContactId = 3;
        builder.X = 5;
        builder.Y = 6;
        Assert.True(builder.TryCreate(out var contact));
        Assert.Equal(3, contact.ContactId);
    }

    [Fact]
    public void HasCompleteSlot_DistinguishesLiftedFromPartial()
    {
        var lifted = new TouchpadContactBuilder { ContactId = 1, X = 10, Y = 20, TipSwitch = false };
        Assert.True(lifted.HasCompleteSlot);
        Assert.False(lifted.TryCreate(out _));

        var partial = new TouchpadContactBuilder { ContactId = 1, X = 10 };
        Assert.False(partial.HasCompleteSlot);
    }

    [Fact]
    public void FingerCount_FollowsParsedContacts_WhenDeviceReportsZero()
    {
        var contacts = new[] { new TouchpadContact(1, 0, 0), new TouchpadContact(2, 0, 0), new TouchpadContact(3, 0, 0) };
        var frame = new ContactFrame(contacts, reportedContactCount: 0, deviceHandle: IntPtr.Zero);
        Assert.Equal(3, frame.FingerCount);
    }

    [Fact]
    public void FingerCount_Zero_WhenNoContactsParsed()
    {
        var frame = new ContactFrame(Array.Empty<TouchpadContact>(), reportedContactCount: 0, deviceHandle: IntPtr.Zero);
        Assert.Equal(0, frame.FingerCount);
    }
}
