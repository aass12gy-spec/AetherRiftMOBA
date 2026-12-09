#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using AetherRift;

namespace AetherRiftEditor
{
    /// <summary>Explicit FBX import pipeline: configures Humanoid rigs, creates prefabs/controllers, and links matching hero assets.</summary>
    public static class AetherHero3DAssetPipeline
    {
        private const string IncomingFolder = "Assets/AetherRift/Characters/Incoming";
        private const string GeneratedFolder = "Assets/AetherRift/Characters/Generated";
        private const string ControllerFolder = "Assets/AetherRift/Characters/Animators";
        private const string HeroFolder = "Assets/AetherRift/Data/Heroes";

        [MenuItem("Aether Rift/05 - Import Humanoid Hero FBX Assets", priority = 5)]
        public static void ImportHeroAssets()
        {
            EnsureFolder(GeneratedFolder);
            EnsureFolder(ControllerFolder);
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { IncomingFolder });
            string[] heroGuids = AssetDatabase.FindAssets("t:AetherHeroDefinition", new[] { HeroFolder });
            List<AetherHeroDefinition> heroes = heroGuids.Select(g => AssetDatabase.LoadAssetAtPath<AetherHeroDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(h => h != null).ToList();
            int prepared = 0, linked = 0, skipped = 0;
            List<string> report = new List<string>();

            foreach (string guid in modelGuids)
            {
                string modelPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!modelPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
                if (importer == null) { skipped++; report.Add("SKIP: Not a ModelImporter: " + modelPath); continue; }

                bool importerChanged = false;
                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importerChanged = true;
                }
                if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importerChanged = true;
                }
                if (!importer.importAnimation)
                {
                    importer.importAnimation = true;
                    importerChanged = true;
                }
                if (importerChanged) importer.SaveAndReimport();

                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (modelAsset == null) { skipped++; report.Add("SKIP: Could not load model root: " + modelPath); continue; }
                if (modelAsset.GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
                {
                    skipped++;
                    report.Add("SKIP: FBX has no SkinnedMeshRenderer; use a character model FBX, not an animation-only FBX: " + modelPath);
                    continue;
                }
                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault(a => a != null && a.isHuman && a.isValid);
                if (avatar == null)
                {
                    skipped++;
                    report.Add("SKIP: Humanoid Avatar mapping failed; inspect the FBX Rig tab: " + modelPath);
                    continue;
                }

                string fileName = Path.GetFileNameWithoutExtension(modelPath);
                string safeName = Sanitize(fileName);
                string prefabPath = GeneratedFolder + "/" + safeName + "_Hero.prefab";
                string controllerPath = ControllerFolder + "/" + safeName + "_Animator.controller";
                RuntimeAnimatorController controller = BuildAnimatorController(modelPath, controllerPath);
                GameObject prefab = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
                if (prefab == null) prefab = UnityEngine.Object.Instantiate(modelAsset);
                prefab.name = safeName + "_Hero";
                Animator animator = prefab.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = prefab.AddComponent<Animator>();
                animator.avatar = avatar;
                if (controller != null) animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
                UnityEngine.Object.DestroyImmediate(prefab);
                if (savedPrefab == null) { skipped++; report.Add("SKIP: Prefab save failed: " + prefabPath); continue; }
                prepared++;

                AetherHeroDefinition matchingHero = FindMatchingHero(heroes, fileName);
                if (matchingHero != null)
                {
                    matchingHero.modelPrefab = savedPrefab;
                    if (controller != null) matchingHero.animatorController = controller;
                    EditorUtility.SetDirty(matchingHero);
                    linked++;
                    report.Add("LINKED: " + matchingHero.displayName + " <= " + modelPath);
                }
                else report.Add("IMPORTED (manual hero assignment required): " + modelPath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            string summary = "FBX files scanned: " + modelGuids.Length +
                "\nHumanoid prefabs created: " + prepared +
                "\nHero definitions linked: " + linked +
                "\nSkipped: " + skipped +
                "\n\n" + (report.Count == 0 ? "No FBX files found. Place licensed FBX files in " + IncomingFolder : string.Join("\n", report.ToArray()));
            Debug.Log("Aether Rift 3D import report\n" + summary);
            EditorUtility.DisplayDialog("Aether Rift | 3D Hero Import", summary, "OK");
        }

        private static RuntimeAnimatorController BuildAnimatorController(string modelPath, string controllerPath)
        {
            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                .Where(c => c != null && !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (File.Exists(controllerPath)) AssetDatabase.DeleteAsset(controllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            if (controller == null) return null;

            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("ComboIndex", AnimatorControllerParameterType.Int);
            string[] triggers = {
                "Hit", "BasicAttack", "BasicAttack_2", "BasicAttack_3",
                "Cast_1", "Cast_2", "Cast_3", "Cast_Ultimate",
                "Victory", "Defeat", "Respawn"
            };
            foreach (string trigger in triggers) controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

            AnimationClip idleClip = FindClip(clips, "idle", "stand", "breath");
            AnimationClip walkClip = FindClip(clips, "walk", "walking");
            AnimationClip runClip = FindClip(clips, "run", "jog", "sprint");
            if (walkClip == null) walkClip = runClip;
            if (idleClip == null) idleClip = walkClip != null ? walkClip : runClip;

            BlendTree locomotionTree = new BlendTree
            {
                name = "Locomotion_BlendTree",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "MoveSpeed",
                useAutomaticThresholds = false
            };
            if (idleClip != null) locomotionTree.AddChild(idleClip, 0f);
            if (walkClip != null && walkClip != idleClip) locomotionTree.AddChild(walkClip, 2.2f);
            if (runClip != null && runClip != idleClip && runClip != walkClip) locomotionTree.AddChild(runClip, 5.0f);
            AssetDatabase.AddObjectToAsset(locomotionTree, controller);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState locomotion = machine.AddState("Locomotion");
            locomotion.motion = locomotionTree;
            machine.defaultState = locomotion;

            int actionStates = 0;
            actionStates += AddActionState(machine, locomotion, "Hit", FindClip(clips, "hit", "damage", "flinch"), "Hit") ? 1 : 0;
            AnimationClip basicAttackClip = FindClip(clips, "basic_attack", "basicattack", "attack_1", "attack1", "melee_attack", "meleeattack");
            if (basicAttackClip == null) basicAttackClip = clips.FirstOrDefault(c => Normalize(c.name) == "attack");
            actionStates += AddActionState(machine, locomotion, "BasicAttack", basicAttackClip, "BasicAttack") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "BasicAttack_2", FindClip(clips, "basic_attack_2", "basicattack2", "attack_2", "attack2", "combo_2", "combo2"), "BasicAttack_2") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "BasicAttack_3", FindClip(clips, "basic_attack_3", "basicattack3", "attack_3", "attack3", "combo_3", "combo3"), "BasicAttack_3") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "Cast_1", FindClip(clips, "cast_1", "cast1", "skill_1", "skill1", "ability_1", "ability1", "spell_1", "spell1"), "Cast_1") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "Cast_2", FindClip(clips, "cast_2", "cast2", "skill_2", "skill2", "ability_2", "ability2", "spell_2", "spell2"), "Cast_2") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "Cast_3", FindClip(clips, "cast_3", "cast3", "skill_3", "skill3", "ability_3", "ability3", "spell_3", "spell3"), "Cast_3") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "Cast_Ultimate", FindClip(clips, "cast_ultimate", "castultimate", "ultimate", "special"), "Cast_Ultimate") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "Victory", FindClip(clips, "victory", "win", "celebrate"), "Victory") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "Defeat", FindClip(clips, "defeat", "lose", "death"), "Defeat") ? 1 : 0;
            actionStates += AddActionState(machine, locomotion, "Respawn", FindClip(clips, "respawn", "revive", "get_up"), "Respawn") ? 1 : 0;

            if (idleClip == null)
                Debug.LogWarning("Aether Rift: no Idle/Walk/Run clip found for " + modelPath + ". The model will be imported, but locomotion animation needs clips.");
            if (actionStates < 7)
                Debug.LogWarning("Aether Rift: only " + actionStates + " action animation clips were recognized in " + modelPath + ". Missing clips can be assigned later in the Animator Controller.");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static bool AddActionState(AnimatorStateMachine machine, AnimatorState locomotionState,
            string stateName, AnimationClip clip, string triggerName)
        {
            if (clip == null) return false;
            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            AnimatorStateTransition enter = machine.AddAnyStateTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.08f;
            enter.canTransitionToSelf = false;
            enter.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
            AnimatorStateTransition exit = state.AddTransition(locomotionState);
            exit.hasExitTime = true;
            exit.exitTime = 0.92f;
            exit.duration = 0.12f;
            return true;
        }

        private static AnimationClip FindClip(AnimationClip[] clips, params string[] tokens)
        {
            // Prefer exact normalized names before partial matches so "Attack 2" is not
            // accidentally selected as the default attack when no Attack 1 clip exists.
            foreach (string token in tokens)
            {
                string normalizedToken = Normalize(token);
                AnimationClip exact = clips.FirstOrDefault(c => Normalize(c.name) == normalizedToken);
                if (exact != null) return exact;
            }
            foreach (string token in tokens)
            {
                string normalizedToken = Normalize(token);
                AnimationClip partial = clips.FirstOrDefault(c => Normalize(c.name).Contains(normalizedToken));
                if (partial != null) return partial;
            }
            return null;
        }

        private static AetherHeroDefinition FindMatchingHero(List<AetherHeroDefinition> heroes, string fileName)
        {
            string normalizedFile = Normalize(fileName);
            return heroes.FirstOrDefault(hero =>
            {
                string id = Normalize(hero.heroId);
                string name = Normalize(hero.displayName);
                return (!string.IsNullOrEmpty(id) && normalizedFile.Contains(id)) ||
                       (!string.IsNullOrEmpty(name) && normalizedFile.Contains(name));
            });
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            char[] chars = value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray();
            return new string(chars);
        }

        private static string Sanitize(string value)
        {
            foreach (char invalid in Path.GetInvalidFileNameChars()) value = value.Replace(invalid, '_');
            return value.Replace(' ', '_');
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
