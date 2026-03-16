using UnityEditor;
using UnityEngine;

public static class CombatTestSetup
{
    private const string CombatControllerPath = "Assets/GeneratedPlayerAnimator.controller";

    [MenuItem("Tools/Adventurer/Setup Selected Player For Combat Test")]
    public static void SetupSelectedPlayerForCombatTest()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            Debug.LogError("Select the player GameObject first.");
            return;
        }

        PlayerMove original = selected.GetComponent<PlayerMove>();
        if (original == null)
        {
            Debug.LogError("Selected GameObject does not have PlayerMove.");
            return;
        }

        Animator animator = selected.GetComponent<Animator>();
        RuntimeAnimatorController combatController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CombatControllerPath);

        if (animator == null || combatController == null)
        {
            Debug.LogError("Animator or GeneratedPlayerAnimator.controller is missing.");
            return;
        }

        Undo.RecordObject(selected, "Setup Combat Test");
        Undo.RecordObject(animator, "Setup Combat Test");

        PlayerMoveCombat combat = Undo.AddComponent<PlayerMoveCombat>(selected);
        combat.speed = original.speed;
        combat.jumpForce = original.jumpForce;
        combat.groundLayer = original.groundLayer;
        combat.jumpCutMultiplier = original.jumpCutMultiplier;
        combat.fallMultiplier = original.fallMultiplier;
        combat.fallDeathY = original.fallDeathY;
        combat.deathQuitDelay = original.deathQuitDelay;

        animator.runtimeAnimatorController = combatController;
        Undo.DestroyObjectImmediate(original);

        EditorUtility.SetDirty(selected);
        EditorUtility.SetDirty(animator);
        Debug.Log("Combat test setup applied to selected player.");
    }
}
