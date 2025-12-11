using System;
using UnityEngine;

/// <summary>
/// Bridges hardware signal callbacks to the ModeSignalBus via events.
/// External hardware adapters can call <see cref="EmitFromHardware"/> when
/// a mode line changes.
/// </summary>
public class HardwareModeSignalSource : MonoBehaviour, IModeSignalSource
{
    [SerializeField] private string sourceName = "Hardware";
    [SerializeField] private ModeSignalBus modeSignalBus;

    public event Action<RobotMode, string> OnModeRequested;

    public string SourceName => sourceName;

    private void Start()
    {
        if (modeSignalBus == null)
        {
            modeSignalBus = GetComponent<ModeSignalBus>();
        }

        if (modeSignalBus != null)
        {
            modeSignalBus.RegisterSource(this);
        }
    }

    /// <summary>
    /// Entry point for hardware adapters to request a new mode.
    /// </summary>
    public void EmitFromHardware(RobotMode mode)
    {
        OnModeRequested?.Invoke(mode, SourceName);
    }
}
