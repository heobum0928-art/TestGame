using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class AdventurerAssetSetup
{
    private const string SourceSpriteFolder = @"C:\game\Adventurer-1.5\Individual Sprites";
    private const string ImportedSpriteFolder = "Assets/Sprites/Player/Imported";
    private const string GeneratedAnimationFolder = "Assets/Animations/Generated";
    private const string ControllerPath = "Assets/GeneratedPlayerAnimator.controller";
    private const float PixelsPerUnit = 25f;

    private sealed class ClipDefinition
    {
        public string ClipName;
        public string Prefix;
        public bool Loop;
        public float Fps;
    }

    [MenuItem("Tools/Adventurer/Import Assets And Rebuild Controller")]
    public static void ImportAssetsAndRebuildController()
    {
        if (!Directory.Exists(SourceSpriteFolder))
        {
            Debug.LogError($"Source folder not found: {SourceSpriteFolder}");
            return;
        }

        EnsureFolder("Assets/Sprites");
        EnsureFolder("Assets/Sprites/Player");
        EnsureFolder(ImportedSpriteFolder);
        EnsureFolder("Assets/Animations");
        EnsureFolder(GeneratedAnimationFolder);

        CopySpritesIntoProject();
        AssetDatabase.Refresh();
        ConfigureImportedSprites();
        AssetDatabase.Refresh();

        Dictionary<string, AnimationClip> clips = BuildAnimationClips();
        BuildAnimatorController(clips);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Adventurer assets imported and PlayerAnimator rebuilt.");
    }

    private static void CopySpritesIntoProject()
    {
        string targetFolder = Path.Combine(Application.dataPath, "Sprites/Player/Imported");

        foreach (string sourceFile in Directory.GetFiles(SourceSpriteFolder, "*.png"))
        {
            string fileName = Path.GetFileName(sourceFile);
            string targetFile = Path.Combine(targetFolder, fileName);
            File.Copy(sourceFile, targetFile, true);
        }
    }

    private static void ConfigureImportedSprites()
    {
        foreach (string assetPath in AssetDatabase.FindAssets("t:Texture2D", new[] { ImportedSpriteFolder })
                     .Select(AssetDatabase.GUIDToAssetPath))
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                continue;

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
            {
                importer.spritePixelsPerUnit = PixelsPerUnit;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (changed)
                importer.SaveAndReimport();
        }
    }

    private static Dictionary<string, AnimationClip> BuildAnimationClips()
    {
        ClipDefinition[] definitions =
        {
            new ClipDefinition { ClipName = "Idle", Prefix = "adventurer-idle-", Loop = true, Fps = 9f },
            new ClipDefinition { ClipName = "Run", Prefix = "adventurer-run-", Loop = true, Fps = 12f },
            new ClipDefinition { ClipName = "Jump", Prefix = "adventurer-jump-", Loop = false, Fps = 10f },
            new ClipDefinition { ClipName = "Fall", Prefix = "adventurer-fall-", Loop = true, Fps = 8f },
            new ClipDefinition { ClipName = "Crouch", Prefix = "adventurer-crouch-", Loop = false, Fps = 10f },
            new ClipDefinition { ClipName = "Slide", Prefix = "adventurer-slide-", Loop = false, Fps = 12f },
            new ClipDefinition { ClipName = "Attack1", Prefix = "adventurer-attack1-", Loop = false, Fps = 12f },
            new ClipDefinition { ClipName = "Attack2", Prefix = "adventurer-attack2-", Loop = false, Fps = 12f },
            new ClipDefinition { ClipName = "Attack3", Prefix = "adventurer-attack3-", Loop = false, Fps = 12f },
            new ClipDefinition { ClipName = "AirAttack1", Prefix = "adventurer-air-attack1-", Loop = false, Fps = 12f },
            new ClipDefinition { ClipName = "Hurt", Prefix = "adventurer-hurt-", Loop = false, Fps = 10f },
            new ClipDefinition { ClipName = "Die", Prefix = "adventurer-die-", Loop = false, Fps = 10f },
        };

        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();

        foreach (ClipDefinition definition in definitions)
        {
            AnimationClip clip = CreateClip(definition);
            if (clip != null)
                clips[definition.ClipName] = clip;
        }

        return clips;
    }

    private static AnimationClip CreateClip(ClipDefinition definition)
    {
        List<Sprite> sprites = definition.ClipName == "Idle"
            ? LoadIdleSprites()
            : LoadSpritesByPrefix(definition.Prefix);

        if (sprites.Count == 0)
        {
            Debug.LogWarning($"No sprites found for clip prefix '{definition.Prefix}'.");
            return null;
        }

        string clipPath = $"{GeneratedAnimationFolder}/{definition.ClipName}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);

        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        clip.frameRate = definition.Fps;

        EditorCurveBinding binding = new EditorCurveBinding
        {
            path = string.Empty,
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };

        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];
        for (int i = 0; i < sprites.Count; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / definition.Fps,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
        SetLoop(clip, definition.Loop);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static List<Sprite> LoadIdleSprites()
    {
        string[] orderedNames =
        {
            "adventurer-idle-00",
            "adventurer-idle-01",
            "adventurer-idle-02",
            "adventurer-idle-03",
            "adventurer-idle-02",
            "adventurer-idle-01",
        };

        return orderedNames
            .Select(LoadSpriteByName)
            .Where(sprite => sprite != null)
            .ToList();
    }

    private static List<Sprite> LoadSpritesByPrefix(string prefix)
    {
        string[] spriteGuids = AssetDatabase.FindAssets("t:Sprite", new[] { ImportedSpriteFolder });
        return spriteGuids
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => Path.GetFileName(path).StartsWith(prefix))
            .OrderBy(path => path)
            .Select(path => AssetDatabase.LoadAssetAtPath<Sprite>(path))
            .Where(sprite => sprite != null)
            .ToList();
    }

    private static Sprite LoadSpriteByName(string baseName)
    {
        string assetPath = $"{ImportedSpriteFolder}/{baseName}.png";
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void BuildAnimatorController(IReadOnlyDictionary<string, AnimationClip> clips)
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorControllerLayer layer = controller.layers[0];
        AnimatorStateMachine stateMachine = layer.stateMachine;

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsSliding", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
        controller.AddParameter("AttackIndex", AnimatorControllerParameterType.Int);
        controller.AddParameter("AttackTrigger", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("AirAttackTrigger", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("DieTrigger", AnimatorControllerParameterType.Trigger);

        AnimatorState idle = AddState(stateMachine, "Idle", clips, new Vector3(240f, 0f));
        AnimatorState run = AddState(stateMachine, "Run", clips, new Vector3(460f, 0f));
        AnimatorState jump = AddState(stateMachine, "Jump", clips, new Vector3(240f, 180f));
        AnimatorState fall = AddState(stateMachine, "Fall", clips, new Vector3(460f, 180f));
        AnimatorState crouch = AddState(stateMachine, "Crouch", clips, new Vector3(240f, -180f));
        AnimatorState slide = AddState(stateMachine, "Slide", clips, new Vector3(460f, -180f));
        AnimatorState attack1 = AddState(stateMachine, "Attack1", clips, new Vector3(700f, 0f));
        AnimatorState attack2 = AddState(stateMachine, "Attack2", clips, new Vector3(900f, 0f));
        AnimatorState attack3 = AddState(stateMachine, "Attack3", clips, new Vector3(1100f, 0f));
        AnimatorState airAttack1 = AddState(stateMachine, "AirAttack1", clips, new Vector3(700f, 180f));
        AnimatorState die = AddState(stateMachine, "Die", clips, new Vector3(700f, -320f));

        stateMachine.defaultState = idle;

        AddTransition(idle, run, false, 0.05f, t => t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed"));
        AddTransition(run, idle, false, 0.05f, t => t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed"));

        AddTransition(idle, jump, false, 0.05f, t =>
        {
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0f, "VerticalSpeed");
        });
        AddTransition(run, jump, false, 0.05f, t =>
        {
            t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0f, "VerticalSpeed");
        });
        AddTransition(jump, fall, false, 0.05f, t => t.AddCondition(AnimatorConditionMode.Less, 0f, "VerticalSpeed"));
        AddTransition(fall, idle, false, 0.05f, t =>
        {
            t.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        });
        AddTransition(fall, run, false, 0.05f, t =>
        {
            t.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        });

        AddTransition(idle, crouch, false, 0.05f, t => t.AddCondition(AnimatorConditionMode.If, 0f, "IsCrouching"));
        AddTransition(run, crouch, false, 0.05f, t => t.AddCondition(AnimatorConditionMode.If, 0f, "IsCrouching"));
        AddTransition(crouch, idle, false, 0.05f, t => t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCrouching"));

        AddAnyStateTransition(stateMachine, slide, false, 0.02f, t => t.AddCondition(AnimatorConditionMode.If, 0f, "IsSliding"));
        AddTransition(slide, idle, true, 0.05f, t => t.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSliding"));

        AddAnyStateTransition(stateMachine, attack1, false, 0.02f, t =>
        {
            t.AddCondition(AnimatorConditionMode.If, 0f, "AttackTrigger");
            t.AddCondition(AnimatorConditionMode.Equals, 1f, "AttackIndex");
        });
        AddAnyStateTransition(stateMachine, attack2, false, 0.02f, t =>
        {
            t.AddCondition(AnimatorConditionMode.If, 0f, "AttackTrigger");
            t.AddCondition(AnimatorConditionMode.Equals, 2f, "AttackIndex");
        });
        AddAnyStateTransition(stateMachine, attack3, false, 0.02f, t =>
        {
            t.AddCondition(AnimatorConditionMode.If, 0f, "AttackTrigger");
            t.AddCondition(AnimatorConditionMode.Equals, 3f, "AttackIndex");
        });
        AddAnyStateTransition(stateMachine, airAttack1, false, 0.02f, t => t.AddCondition(AnimatorConditionMode.If, 0f, "AirAttackTrigger"));

        AddReturnTransition(attack1, idle);
        AddReturnTransition(attack2, idle);
        AddReturnTransition(attack3, idle);
        AddReturnTransition(airAttack1, fall);

        AddAnyStateTransition(stateMachine, die, false, 0.02f, t => t.AddCondition(AnimatorConditionMode.If, 0f, "DieTrigger"));
    }

    private static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, IReadOnlyDictionary<string, AnimationClip> clips, Vector3 position)
    {
        AnimatorState state = stateMachine.AddState(name, position);
        if (clips.TryGetValue(name, out AnimationClip clip))
            state.motion = clip;
        else
            Debug.LogWarning($"Missing clip for state '{name}'.");

        return state;
    }

    private static void AddReturnTransition(AnimatorState fromState, AnimatorState toState)
    {
        AddTransition(fromState, toState, true, 0.05f, null);
    }

    private static void AddTransition(AnimatorState fromState, AnimatorState toState, bool hasExitTime, float duration, System.Action<AnimatorStateTransition> configure)
    {
        AnimatorStateTransition transition = fromState.AddTransition(toState);
        transition.hasExitTime = hasExitTime;
        transition.exitTime = hasExitTime ? 0.95f : 0f;
        transition.duration = duration;
        transition.hasFixedDuration = true;
        transition.interruptionSource = TransitionInterruptionSource.None;
        configure?.Invoke(transition);
    }

    private static void AddAnyStateTransition(AnimatorStateMachine stateMachine, AnimatorState toState, bool hasExitTime, float duration, System.Action<AnimatorStateTransition> configure)
    {
        AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(toState);
        transition.hasExitTime = hasExitTime;
        transition.exitTime = 0f;
        transition.duration = duration;
        transition.hasFixedDuration = true;
        transition.canTransitionToSelf = false;
        configure?.Invoke(transition);
    }

    private static void SetLoop(AnimationClip clip, bool loop)
    {
        SerializedObject serializedClip = new SerializedObject(clip);
        SerializedProperty settings = serializedClip.FindProperty("m_AnimationClipSettings");
        if (settings != null)
        {
            SerializedProperty loopTime = settings.FindPropertyRelative("m_LoopTime");
            if (loopTime != null)
                loopTime.boolValue = loop;
        }

        serializedClip.ApplyModifiedProperties();
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
            return;

        int lastSlash = assetPath.LastIndexOf('/');
        string parent = assetPath.Substring(0, lastSlash);
        string folderName = assetPath.Substring(lastSlash + 1);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
