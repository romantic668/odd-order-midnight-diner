using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace OddOrder.UI
{
    /// <summary>
    /// All pointing goes through Unity's EventSystem: uGUI buttons for the interface and a
    /// PhysicsRaycaster on the camera for 3D stations and customers. That gives identical
    /// behaviour for the mouse in the Editor and touch on a phone, with no per-platform code.
    /// This component only makes sure that setup exists and handles the back / Escape key.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameInput : MonoBehaviour
    {
        [SerializeField] private UIRoot ui;
        [SerializeField] private Camera worldCamera;

        public void Configure(UIRoot root, Camera cameraToUse)
        {
            ui = root;
            worldCamera = cameraToUse;
        }

        private void Awake()
        {
            var eventSystem = EventSystem.current != null ? EventSystem.current : FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var go = new GameObject("EventSystem");
                eventSystem = go.AddComponent<EventSystem>();
            }

            var module = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (module == null) module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null) module.AssignDefaultActions();

            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera != null && worldCamera.GetComponent<PhysicsRaycaster>() == null)
                worldCamera.gameObject.AddComponent<PhysicsRaycaster>();
        }

        private void Update()
        {
            // The Android back button arrives as Escape in the Input System.
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && ui != null) ui.OnBack();
        }
    }
}
