namespace Velaptor.Input;

public interface IGameController : IAppInput<GameControllerState>
{
    void EnableAll();

    void DisableAll();

    void SetEnableState(int id, bool enabled);

    bool GetEnableState(int id);

    bool HasRumble(int id);

    void RumbleLight(float intensity);

    void RumbleLight(float intensity, uint durationMs);

    void RumbleLight(int id, float intensity, uint durationMs);

    void RumbleHeavy(float intensity);

    void RumbleHeavy(float intensity, uint durationMs);

    void RumbleHeavy(int id, float intensity, uint durationMs);

    void StopLightRumble(int id);

    void StopHeavyRumble(int id);

    void StopAllRumble();

    void StopAllRumble(int id);
}
