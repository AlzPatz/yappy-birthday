using Yak2D;
using YappyBirthday.Audio;

namespace YappyBirthday.Scenes;

/// <summary>What the app hands a scene each frame: the yak2d drawing/input services and loaded resources.</summary>
public sealed record SceneDrawContext(
    IDrawing Drawing,
    IInput Input,
    IDrawStage Stage,
    ITexture TargetTexture,
    IFont Font,
    SoundManager Sound);
