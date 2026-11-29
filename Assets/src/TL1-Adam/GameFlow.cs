using System.Collections.Generic;
using UnityEngine;

// The ordered list of stages. Create one: Assets > Create > TL1 > Game Flow,
// then right-click its header > "Fill with default flow".
[CreateAssetMenu(fileName = "GameFlow", menuName = "TL1/Game Flow")]
public class GameFlow : ScriptableObject
{
    public string mainMenuScene = "S0-MainMenu";
    public List<StageStep> steps = new List<StageStep>();
    public StageStep lossStep = new StageStep("S9-Loss", StageType.Loss, FailureBehavior.Continue, 1f, false);

    [ContextMenu("Fill with default flow")]
    public void FillDefaultFlow()
    {
        steps = new List<StageStep>
        {
            new StageStep("S1-Tutorial", StageType.Tutorial, FailureBehavior.Retry),
            new StageStep("S2,S8-Chapel", StageType.Hub, FailureBehavior.Continue),
            new StageStep("S3-RunGun-Transition", StageType.RunGun),
        };

        // Five rounds of combat then a date. The fifth date is the mother-in-law:
        // failing it ends the run, failing earlier ones only counts against you.
        for (int round = 1; round <= 5; round++)
        {
            steps.Add(new StageStep("S3-S7-GameplayLoop", StageType.Combat));
            steps.Add(new StageStep("S3-S7-Dating", StageType.Dating,
                round == 5 ? FailureBehavior.EndRun : FailureBehavior.Continue));
        }

        steps.Add(new StageStep("S2,S8-Chapel", StageType.Win, FailureBehavior.Continue, 1f, false));
        lossStep = new StageStep("S9-Loss", StageType.Loss, FailureBehavior.Continue, 1f, false);

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}
