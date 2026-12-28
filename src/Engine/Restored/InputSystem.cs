using Star3D.Events;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Star3D.InputSystem;

[DisallowMultipleComponent]
public sealed partial class PlayerInputManager : MonoBehaviour
{
    [Serializable]
    public class PlayerJoinedEvent : UnityEvent<PlayerInput>
    {
    }

    [Serializable]
    public class PlayerLeftEvent : UnityEvent<PlayerInput>
    {
    }

    private readonly List<(PlayerInput p, InputDevice d)> with = new List<(PlayerInput, InputDevice)>();

    public static PlayerInputManager instance { get; private set; }

    [Show]
    public GameObject playerPrefab { get; set; }

    [Show]
    public PlayerJoinBehavior joinBehavior { get; set; }

    [Show]
    public string joinAction { get; set; } = "Join";

    [Show]
    public InputActionAsset joinActions { get; set; }

    [Show]
    public bool joiningEnabledByDefault { get; set; } = true;

    [Show]
    [Tooltip("-1 is without a limit")]
    public int maxPlayerCount { get; set; } = -1;

    [Show]
    public bool splitScreen { get; set; }

    [Show]
    [Tooltip("Keeps the shape of the screen in every part, even if some room stays empty")]
    public bool maintainAspectRatioInSplitScreen { get; set; }

    [Show]
    public Rect splitScreenArea { get; set; } = new Rect(0f, 0f, 1f, 1f);

    [Show]
    public PlayerJoinedEvent playerJoinedEvent { get; set; } = new PlayerJoinedEvent();

    [Show]
    public PlayerLeftEvent playerLeftEvent { get; set; } = new PlayerLeftEvent();

    public bool joiningEnabled { get; private set; }

    public int playerCount => Enumerable.Count(with, ((PlayerInput p, InputDevice d) x) => x.p != null && !x.p.destroyed);

    public event Action<PlayerInput> onPlayerJoined;

    public event Action<PlayerInput> onPlayerLeft;

    private void OnEnable()
    {
        instance = this;
        if (joiningEnabledByDefault)
        {
            EnableJoining();
        }
    }

    private void OnDisable()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public void EnableJoining()
    {
        joiningEnabled = true;
    }

    public void DisableJoining()
    {
        joiningEnabled = false;
    }

    private void Update()
    {
        for (int num = with.Count - 1; num >= 0; num--)
        {
            if (with[num].p == null || with[num].p.destroyed)
            {
                PlayerInput item = with[num].p;
                with.RemoveAt(num);
                onPlayerLeft?.Invoke(item);
                playerLeftEvent.Invoke(item);
                gameObject.SendMessage("OnPlayerLeft", item, SendMessageOptions.DontRequireReceiver);
                Split();
            }
        }
        if (!joiningEnabled || joinBehavior == PlayerJoinBehavior.JoinPlayersManually)
        {
            return;
        }
        if (joinBehavior == PlayerJoinBehavior.JoinPlayersWhenJoinActionIsTriggered)
        {
            InputAction inputAction = joinActions?.FindAction(joinAction);
            if (inputAction == null)
            {
                return;
            }
            if (!inputAction.enabled)
            {
                inputAction.Enable();
            }
            if (inputAction.WasPressedThisFrame())
            {
                InputDevice inputDevice = inputAction.activeControl?.device;
                if (inputDevice != null && !Taken(inputDevice))
                {
                    JoinPlayer(-1, -1, null, inputDevice);
                }
            }
            return;
        }
        foreach (InputDevice device in InputSystem.devices)
        {
            if (!Taken(device) && (device is Gamepad || device is Keyboard || device is Touchscreen) && Pressed(device))
            {
                JoinPlayer(-1, -1, null, device);
            }
        }
    }

    private bool Taken(InputDevice d)
    {
        return with.Any(((PlayerInput p, InputDevice d) x) => x.d == d);
    }

    private static bool Pressed(InputDevice d)
    {
        if (!(d is Gamepad gamepad))
        {
            if (!(d is Keyboard keyboard))
            {
                if (d is Touchscreen touchscreen)
                {
                    return touchscreen.primaryTouch.press.wasPressedThisFrame;
                }
                return false;
            }
            return keyboard.anyKey.wasPressedThisFrame;
        }
        return gamepad.buttonSouth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame || gamepad.buttonWest.wasPressedThisFrame || gamepad.buttonNorth.wasPressedThisFrame;
    }

    public PlayerInput JoinPlayer(int playerIndex = -1, int splitScreenIndex = -1, string controlScheme = null, InputDevice pairWithDevice = null)
    {
        if ((maxPlayerCount >= 0 && playerCount >= maxPlayerCount) || playerPrefab == null)
        {
            if (playerPrefab == null)
            {
                Debug.LogWarning("The Player Input Manager needs a player prefab", this);
            }
            return null;
        }
        PlayerInput componentInChildren = Object.Instantiate(playerPrefab).GetComponentInChildren<PlayerInput>(includeInactive: true);
        if (componentInChildren == null)
        {
            Debug.LogWarning("The player prefab has no Player Input", this);
            return null;
        }
        if (pairWithDevice != null)
        {
            componentInChildren.Pair(pairWithDevice);
        }
        with.Add((componentInChildren, pairWithDevice));
        onPlayerJoined?.Invoke(componentInChildren);
        playerJoinedEvent.Invoke(componentInChildren);
        gameObject.SendMessage("OnPlayerJoined", componentInChildren, SendMessageOptions.DontRequireReceiver);
        Split();
        return componentInChildren;
    }

    public void JoinPlayerFromUI()
    {
        JoinPlayer();
    }

    private void Split()
    {
        if (!splitScreen)
        {
            return;
        }
        Camera[] array = (from x in with
            where x.p != null && !x.p.destroyed
            select (!(x.p.camera != null)) ? x.p.GetComponentInChildren<Camera>(includeInactive: true) : x.p.camera into x
            where x != null
            select x).ToArray();
        int num = array.Length;
        if (num != 0)
        {
            int num2 = (int)MathF.Ceiling(MathF.Sqrt(num));
            int num3 = (maintainAspectRatioInSplitScreen ? num2 : ((num + num2 - 1) / num2));
            if (Screen.height > Screen.width)
            {
                int num4 = num3;
                num3 = num2;
                num2 = num4;
            }
            Rect rect = splitScreenArea;
            for (int num5 = 0; num5 < num; num5++)
            {
                float num6 = rect.width / (float)num2;
                float num7 = rect.height / (float)num3;
                array[num5].rect = new Rect(rect.x + (float)(num5 % num2) * num6, rect.y + (float)(num3 - 1 - num5 / num2) * num7, num6, num7);
            }
        }
    }
}

public enum PlayerJoinBehavior
{
    JoinPlayersWhenButtonIsPressed,
    JoinPlayersWhenJoinActionIsTriggered,
    JoinPlayersManually
}
