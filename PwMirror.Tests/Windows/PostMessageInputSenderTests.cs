using PwMirror.Core.Models;
using PwMirror.Windows.InputSender;

namespace PwMirror.Tests.Windows;

public sealed class PostMessageInputSenderTests
{
    [Fact]
    public void KeyDownBuildsWin32KeyboardMessage()
    {
        var message = PostMessageInputSender.CreateMessage(MirrorKey.F1, KeyTransition.Down);
        var parameters = unchecked((uint)message.MessageParameters.ToInt64());

        Assert.Equal(0x0100u, message.MessageId);
        Assert.Equal((nuint)0x70u, message.VirtualKeyCode);
        Assert.Equal(1u, parameters & 0xFFFFu);
        Assert.NotEqual(0u, parameters & 0x00FF_0000u);
        Assert.Equal(0u, parameters & 0xC000_0000u);
    }

    [Fact]
    public void KeyUpSetsPreviousAndTransitionStateFlags()
    {
        var message = PostMessageInputSender.CreateMessage(MirrorKey.D9, KeyTransition.Up);
        var parameters = unchecked((uint)message.MessageParameters.ToInt64());

        Assert.Equal(0x0101u, message.MessageId);
        Assert.Equal((nuint)0x39u, message.VirtualKeyCode);
        Assert.Equal(0xC000_0000u, parameters & 0xC000_0000u);
    }

    [Theory]
    [InlineData(MirrorKey.Space, 0x20u)]
    [InlineData(MirrorKey.F8, 0x77u)]
    [InlineData(MirrorKey.D1, 0x31u)]
    public void SupportedKeysMapToExpectedVirtualKeyCode(MirrorKey key, uint expected)
    {
        var message = PostMessageInputSender.CreateMessage(key, KeyTransition.Down);

        Assert.Equal((nuint)expected, message.VirtualKeyCode);
    }

    [Fact]
    public void SenderRejectsZeroWindowHandle()
    {
        var sender = new PostMessageInputSender();

        Assert.Throws<ArgumentException>(
            () => sender.SendKeyEvent(nint.Zero, MirrorKey.F1, KeyTransition.Down));
    }
}
