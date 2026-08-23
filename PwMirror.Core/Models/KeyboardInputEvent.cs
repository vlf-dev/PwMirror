namespace PwMirror.Core.Models;

public readonly record struct KeyboardInputEvent(
    MirrorKey Key,
    KeyTransition Transition);
