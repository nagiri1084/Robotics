using System;
using System.Collections.Generic;
using UnityEngine;

public interface IModeSignalSource
{
    event Action<RobotMode, string> OnModeRequested;
    string SourceName { get; }
}

/// <summary>
/// Central hub that normalizes mode requests from UI and hardware sources
/// before updating the RobotSignalManager.
/// </summary>
public class ModeSignalBus : MonoBehaviour
{
    [Tooltip("Optional sources that push mode requests into this bus.")]
    [SerializeField] private List<MonoBehaviour> signalSources = new List<MonoBehaviour>();

    private RobotSignalManager signalManager;
    private string robotID;

    public void Initialize(string robotId, RobotSignalManager manager)
    {
        robotID = robotId;
        signalManager = manager;
        SubscribeToSources();
    }

    private void Awake()
    {
        signalManager = RobotSignalManager.Instance;
    }

    private void OnEnable()
    {
        SubscribeToSources();
    }

    private void OnDisable()
    {
        UnsubscribeFromSources();
    }

    public void RegisterSource(IModeSignalSource source)
    {
        if (source == null)
            return;

        source.OnModeRequested += HandleModeRequest;
    }

    public void UnregisterSource(IModeSignalSource source)
    {
        if (source == null)
            return;

        source.OnModeRequested -= HandleModeRequest;
    }

    public void RequestMode(RobotMode mode, string sourceName = "Unknown")
    {
        HandleModeRequest(mode, sourceName);
    }

    private void SubscribeToSources()
    {
        foreach (var behaviour in signalSources)
        {
            if (behaviour is IModeSignalSource source)
            {
                RegisterSource(source);
            }
        }
    }

    private void UnsubscribeFromSources()
    {
        foreach (var behaviour in signalSources)
        {
            if (behaviour is IModeSignalSource source)
            {
                UnregisterSource(source);
            }
        }
    }

    private void HandleModeRequest(RobotMode mode, string sourceName)
    {
        if (signalManager == null || string.IsNullOrEmpty(robotID))
            return;

        signalManager.ResetAllSignals(robotID);
        signalManager.SetMode(robotID, mode);
        Debug.Log($"[ModeSignalBus] Mode '{mode}' requested by {sourceName} for {robotID}.");
    }
}
