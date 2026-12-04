using BepInEx;
using BepInEx.Configuration;
using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Pun;
using REPOLib.Modules;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

[BepInPlugin("com.HalHally.f_a_r_t_", "F.A.R.T.", "1.1.0")]
[BepInDependency("REPOLib", BepInDependency.DependencyFlags.HardDependency)]
public class FartMod : BaseUnityPlugin
{
    public static List<AudioClip> FartClips = new List<AudioClip>();
    private static float _lastFartTime;

    public static ConfigEntry<int> MasterVolume;
    public static ConfigEntry<bool> RandomPitchEnabled;
    public static ConfigEntry<float> PitchVariation;
    public static ConfigEntry<bool> TumbleEnabled, JumpEnabled, SlidingEnabled, SprintEnabled, CrouchEnabled;
    public static ConfigEntry<int> TumbleChance, JumpChance, SlidingChance, SprintChance, CrouchChance;

    public static ConfigEntry<bool> DashEnabled;
    public static ConfigEntry<bool> TumbleDash, JumpDash, SlidingDash, SprintDash, CrouchDash;
    public static ConfigEntry<float> DashMinForce, DashMaxForce;
    public static ConfigEntry<int> DashChance, DashJackpotChance;
    private const float DashJackpotForce = 15f;
    // Horizontal speed above which the player counts as moving
    private const float MovingSpeed = 0.5f;
    // Horizontal velocity at the moment the tumble started
    private static Vector3 _tumbleStartVelocity;
    // A standing tumble only gets a small hop
    private const float StandingTumbleScale = 0.5f;
    // Upward speed given to a player who is not tumbling
    private const float GroundLiftScale = 0.6f;
    // Sideways pushes fade through the game's movement smoothing, so they need more than a tumble push
    private const float GroundDashScale = 2.5f;
    // true while the local player's current tumble was started by their own input
    private static bool _voluntaryTumble;

    public static NetworkedEvent FartNetworkEvent;
    internal static new BepInEx.Logging.ManualLogSource Logger;

    private static readonly AccessTools.FieldRef<PlayerController, bool> JumpImpulseRef =
        AccessTools.FieldRefAccess<PlayerController, bool>("JumpImpulse");
    private static readonly AccessTools.FieldRef<PlayerAvatar, bool> IsTumblingRef =
        AccessTools.FieldRefAccess<PlayerAvatar, bool>("isTumbling");
    private static readonly AccessTools.FieldRef<PlayerAvatar, PlayerTumble> TumbleRef =
        AccessTools.FieldRefAccess<PlayerAvatar, PlayerTumble>("tumble");
    private static readonly AccessTools.FieldRef<PlayerController, bool> ToggleCrouchRef =
        AccessTools.FieldRefAccess<PlayerController, bool>("toggleCrouch");

    void Awake()
    {
        Logger = base.Logger;
        InitConfig();
        LoadAudioFiles();
        new Harmony("com.HalHally.f_a_r_t_").PatchAll();
        FartNetworkEvent = new NetworkedEvent("FartEvent_UniqueKey", OnFartReceived);
    }

    public static bool TryFart(Vector3 pos, bool enabled, int chance)
    {
        if (!enabled || !PhotonNetwork.InRoom) return false;
        if (Time.time - _lastFartTime < 0.1f) return false;
        if (Random.Range(0, 100) >= chance) return false;

        _lastFartTime = Time.time;
        FartNetworkEvent.RaiseEvent(
            new object[] { pos, PhotonNetwork.LocalPlayer.ActorNumber },
            NetworkingEvents.RaiseAll,
            SendOptions.SendReliable);
        return true;
    }

    // Not every fart pushes: roll once for each fart that could
    private static bool RollDash()
    {
        return Random.Range(0, 100) < DashChance.Value;
    }

    private static float RollDashForce(out bool jackpot)
    {
        jackpot = Random.Range(0, 100) < DashJackpotChance.Value;
        if (jackpot) return DashJackpotForce;
        return Random.Range(
            Mathf.Min(DashMinForce.Value, DashMaxForce.Value),
            Mathf.Max(DashMinForce.Value, DashMaxForce.Value));
    }

    // Direction of the horizontal movement, or zero when there is none
    private static Vector3 MoveDirection(Vector3 velocity)
    {
        velocity.y = 0f;
        return velocity.magnitude > MovingSpeed ? velocity.normalized : Vector3.zero;
    }

    private static void TryTumbleDash(PlayerAvatar avatar)
    {
        if (!DashEnabled.Value || !TumbleDash.Value || !_voluntaryTumble) return;
        PlayerTumble tumble = TumbleRef(avatar);
        if (tumble == null || !RollDash()) return;

        float force = RollDashForce(out bool jackpot);
        // Same call path as the vanilla Tumble Launch upgrade. The thrust points up and leans toward
        // the movement; standing still it is only a small hop straight up.
        Vector3 move = MoveDirection(_tumbleStartVelocity);
        bool moving = move != Vector3.zero;
        if (!moving) force *= StandingTumbleScale;
        tumble.TumbleForce((Vector3.up + move).normalized * force);
        Logger.LogInfo($"Fart dash: action=Tumble moving={moving} force={force:0.0} jackpot={jackpot}");
    }

    private static void TryGroundDash(PlayerController pc, ConfigEntry<bool> actionDash)
    {
        if (!DashEnabled.Value || !actionDash.Value) return;
        PlayerAvatar avatar = pc.playerAvatarScript;
        if (IsTumblingRef(avatar) || pc.rb == null || !RollDash()) return;

        float force = RollDashForce(out bool jackpot);
        Vector3 move = MoveDirection(pc.rb.linearVelocity);
        // A sprint only speeds the player up along the way they are going. At the very start of a sprint
        // the body may not be moving yet, so the movement input stands in for it.
        bool sprint = actionDash == SprintDash;
        if (sprint && move == Vector3.zero) move = pc.transform.TransformDirection(pc.InputDirectionRaw).normalized;
        float lift = sprint ? 0f : force * GroundLiftScale;
        // The game's movement only takes a horizontal push, so the lift goes to the body directly
        if (lift > 0f) pc.rb.AddForce(Vector3.up * lift, ForceMode.VelocityChange);
        if (move != Vector3.zero) pc.ForceImpulse(move * (force * GroundDashScale));
        Logger.LogInfo($"Fart dash: action={actionDash.Definition.Section} moving={move != Vector3.zero} force={force:0.0} lift={lift:0.0} jackpot={jackpot}");
    }

    // Crouching is also forced by the game (tumbling, revive), so require the player's own crouch input
    private static bool IsOwnCrouch(PlayerController pc)
    {
        return !pc.Sliding && (SemiFunc.InputHold(InputKey.Crouch) || ToggleCrouchRef(pc));
    }

    private static void OnFartReceived(EventData photonEvent)
    {
        var data = (object[])photonEvent.CustomData;
        PlayLocalFartSound((Vector3)data[0]);
        AlertNearbyEnemies((Vector3)data[0], (int)data[1]);
    }

    private static void PlayLocalFartSound(Vector3 pos)
    {
        if (FartClips.Count == 0 || AudioManager.instance == null) return;

        GameObject audioObj = Instantiate(AudioManager.instance.AudioDefault, pos + Vector3.up * 1.2f, Quaternion.identity);
        try { REPOLib.Modules.Utilities.FixAudioMixerGroups(audioObj); } catch { }

        AudioSource source = audioObj.GetComponent<AudioSource>() ?? audioObj.AddComponent<AudioSource>();
        AudioClip clip = FartClips[Random.Range(0, FartClips.Count)];
        source.clip = clip;
        source.volume = MasterVolume.Value / 100f;

        // mp3特有の減衰バグ対策
        if (source.spatialBlend > 0f)
            source.minDistance = Mathf.Max(source.minDistance, 3.0f);

        if (RandomPitchEnabled.Value)
            source.pitch = Mathf.Clamp(1.0f + Random.Range(-PitchVariation.Value, PitchVariation.Value), 0.2f, 1.8f);

        if (AudioManager.instance.SoundsParent != null)
            audioObj.transform.SetParent(AudioManager.instance.SoundsParent);

        source.Play();
        Destroy(audioObj, clip.length + 0.5f);
    }

    public static void AlertNearbyEnemies(Vector3 fartPosition, int actorNumber)
    {
        if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

        foreach (EnemyHunter hunter in GameObject.FindObjectsOfType<EnemyHunter>())
        {
            if (Vector3.Distance(fartPosition, hunter.transform.position) > 20f) continue;
            try
            {
                AccessTools.Field(typeof(EnemyHunter), "shootFast").SetValue(hunter, true);
                AccessTools.Field(typeof(EnemyHunter), "investigatePoint").SetValue(hunter, fartPosition);
                AccessTools.Field(typeof(EnemyHunter), "investigatePathfindOnly").SetValue(hunter, false);
                AccessTools.Method(typeof(EnemyHunter), "InvestigateTransformGet").Invoke(hunter, null);

                var pv = (PhotonView)AccessTools.Field(typeof(EnemyHunter), "photonView").GetValue(hunter);
                if (SemiFunc.IsMultiplayer() && pv != null)
                    pv.RPC("UpdateInvestigationPoint", RpcTarget.Others, fartPosition);

                AccessTools.Method(typeof(EnemyHunter), "UpdateState")
                    .Invoke(hunter, new object[] { EnemyHunter.State.Investigate });
            }
            catch (System.Exception ex) { Logger.LogError(ex.Message); }
        }
    }

    private static PlayerStateTracker GetTracker(PlayerController pc)
    {
        PlayerStateTracker t = pc.GetComponent<PlayerStateTracker>();
        return t ? t : pc.gameObject.AddComponent<PlayerStateTracker>();
    }

    public class PlayerStateTracker : MonoBehaviour
    {
        public bool lastSliding, lastSprinting, lastCrouching, lastTumbling, lastJumpImpulse;
    }

    private void InitConfig()
    {
        MasterVolume = Config.Bind("General", "Volume", 100, new ConfigDescription("Volume", new AcceptableValueRange<int>(0, 100)));
        TumbleEnabled = Config.Bind("Tumble", "Enabled", true);
        TumbleChance = Config.Bind("Tumble", "FartRate", 30, new ConfigDescription("Chance of farting when tumbling", new AcceptableValueRange<int>(0, 100)));
        JumpEnabled = Config.Bind("Jump", "Enabled", true);
        JumpChance = Config.Bind("Jump", "FartRate", 15, new ConfigDescription("Chance of farting when jumping", new AcceptableValueRange<int>(0, 100)));
        SlidingEnabled = Config.Bind("Sliding", "Enabled", true);
        SlidingChance = Config.Bind("Sliding", "FartRate", 25, new ConfigDescription("Chance of farting when sliding", new AcceptableValueRange<int>(0, 100)));
        SprintEnabled = Config.Bind("Sprint", "Enabled", true);
        SprintChance = Config.Bind("Sprint", "FartRate", 20, new ConfigDescription("Chance of farting while sprinting", new AcceptableValueRange<int>(0, 100)));
        CrouchEnabled = Config.Bind("Crouch", "Enabled", true);
        CrouchChance = Config.Bind("Crouch", "FartRate", 10, new ConfigDescription("Chance of farting when crouching", new AcceptableValueRange<int>(0, 100)));
        RandomPitchEnabled = Config.Bind("Audio", "RandomPitchEnabled", true);
        PitchVariation = Config.Bind("Audio", "PitchVariation", 0.50f, new ConfigDescription("Pitch variation range", new AcceptableValueRange<float>(0f, 1f)));
        DashEnabled = Config.Bind("Dash", "Enabled", true, "Master switch for the dash. Choose the actions with FartDash in each action section");
        DashChance = Config.Bind("Dash", "DashRate", 70, new ConfigDescription("Chance that a fart also gives a dash", new AcceptableValueRange<int>(0, 100)));
        TumbleDash = BindActionDash("Tumble", true);
        JumpDash = BindActionDash("Jump", true);
        SlidingDash = BindActionDash("Sliding", true);
        SprintDash = BindActionDash("Sprint", true);
        CrouchDash = BindActionDash("Crouch", true);
        DashMinForce = Config.Bind("Dash", "MinForce", 5f, new ConfigDescription("Weakest dash", new AcceptableValueRange<float>(0f, 15f)));
        DashMaxForce = Config.Bind("Dash", "MaxForce", 10f, new ConfigDescription("Strongest dash", new AcceptableValueRange<float>(0f, 15f)));
        DashJackpotChance = Config.Bind("Dash", "JackpotRate", 5, new ConfigDescription("Chance that a dash is a huge one", new AcceptableValueRange<int>(0, 100)));
    }

    private ConfigEntry<bool> BindActionDash(string section, bool defaultValue)
    {
        return Config.Bind(section, "FartDash", defaultValue, section == "Sprint"
            ? "A fart from this action pushes you the way you are going"
            : "A fart from this action lifts you, leaning toward your movement");
    }

    private void LoadAudioFiles()
    {
        var pluginFolder = Path.GetDirectoryName(Info.Location);
        foreach (var file in Directory.GetFiles(pluginFolder, "*.mp3"))
            StartCoroutine(LoadFartSound(file));
    }

    IEnumerator LoadFartSound(string path)
    {
        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(new System.Uri(path).AbsoluteUri, AudioType.MPEG))
        {
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.Success)
                FartClips.Add(DownloadHandlerAudioClip.GetContent(www));
        }
    }

    [HarmonyPatch(typeof(PlayerController), "Update")]
    public static class JumpMonitorPatch
    {
        static void Postfix(PlayerController __instance)
        {
            if (__instance.playerAvatarScript == null || !__instance.playerAvatarScript.photonView.IsMine) return;
            var jumpImpulse = JumpImpulseRef(__instance);
            PlayerStateTracker tracker = GetTracker(__instance);
            if (jumpImpulse && !tracker.lastJumpImpulse && TryFart(__instance.transform.position, JumpEnabled.Value, JumpChance.Value))
                TryGroundDash(__instance, JumpDash);
            tracker.lastJumpImpulse = jumpImpulse;
        }
    }

    // The host broadcasts every tumble together with whether the player asked for it
    [HarmonyPatch(typeof(PlayerTumble), "TumbleSetRPC")]
    public static class TumbleSourcePatch
    {
        // Read the speed before the tumble takes over the player's body
        static void Prefix(PlayerTumble __instance, bool _isTumbling)
        {
            if (!_isTumbling || __instance.playerAvatar == null || !__instance.playerAvatar.photonView.IsMine) return;
            PlayerController pc = PlayerController.instance;
            if (pc == null || pc.rb == null) return;
            _tumbleStartVelocity = pc.rb.linearVelocity;
        }

        static void Postfix(PlayerTumble __instance, bool _isTumbling, bool _playerInput)
        {
            if (__instance.playerAvatar == null || !__instance.playerAvatar.photonView.IsMine) return;
            _voluntaryTumble = _isTumbling && _playerInput;
        }
    }

    [HarmonyPatch(typeof(PlayerController), "ChangeState")]
    public static class ActionMonitorPatch
    {
        static void Postfix(PlayerController __instance)
        {
            if (__instance.playerAvatarScript == null || !__instance.playerAvatarScript.photonView.IsMine) return;
            PlayerStateTracker tracker = GetTracker(__instance);
            var currentTumbling = IsTumblingRef(__instance.playerAvatarScript);

            if (currentTumbling && !tracker.lastTumbling && TryFart(__instance.transform.position, TumbleEnabled.Value, TumbleChance.Value))
                TryTumbleDash(__instance.playerAvatarScript);
            if (__instance.Sliding && !tracker.lastSliding && TryFart(__instance.transform.position, SlidingEnabled.Value, SlidingChance.Value))
                TryGroundDash(__instance, SlidingDash);
            if (__instance.sprinting && !tracker.lastSprinting && TryFart(__instance.transform.position, SprintEnabled.Value, SprintChance.Value))
                TryGroundDash(__instance, SprintDash);
            if (__instance.Crouching && !tracker.lastCrouching && TryFart(__instance.transform.position, CrouchEnabled.Value, CrouchChance.Value)
                && IsOwnCrouch(__instance))
                TryGroundDash(__instance, CrouchDash);

            tracker.lastTumbling = currentTumbling;
            tracker.lastSliding = __instance.Sliding;
            tracker.lastSprinting = __instance.sprinting;
            tracker.lastCrouching = __instance.Crouching;
        }
    }
}
