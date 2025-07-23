// === LengthCorrectionConfig.cs ===
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CorrectionSetting
{
    public int sourceIndex;
    public int targetIndex;
}

[CreateAssetMenu(fileName = "LengthCorrectionConfig", menuName = "Robotics/LengthCorrectionConfig")]
public class LengthCorrectionConfig : ScriptableObject
{
    public bool applyCorrection = true;

    [Tooltip("길이 보정 매핑 리스트 (source → target)")]
    public List<CorrectionSetting> correctionMap = new List<CorrectionSetting>()
    {
        new CorrectionSetting(){ sourceIndex = 1, targetIndex = 3 },
        new CorrectionSetting(){ sourceIndex = 3, targetIndex = 1 }
    };
}
