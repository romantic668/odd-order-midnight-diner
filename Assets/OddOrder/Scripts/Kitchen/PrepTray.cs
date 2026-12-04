using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// The pass where the active order is assembled. Shows the ingredients added so far, then
    /// the finished dish, and hands the plate over when it is served.
    /// </summary>
    public class PrepTray : MonoBehaviour
    {
        [Tooltip("Where the plate sits.")]
        public Transform plateAnchor;
        [Tooltip("Glowing ring shown while a finished dish is waiting to be served.")]
        public GameObject readyGlow;

        private Transform content;
        private bool away;

        private Transform Anchor => plateAnchor != null ? plateAnchor : transform;

        private void Awake()
        {
            if (readyGlow != null) readyGlow.SetActive(false);
        }

        /// <summary>Rebuilds the tray for an order (or clears it for null).</summary>
        public void Show(Order order, bool celebrate = false)
        {
            Clear();
            if (order == null || !order.IsOpen) return;

            content = ArtKit.Group("Plate In Progress", Anchor);

            if (order.PrepComplete)
            {
                Transform dish;
                if (order.Dish.platePrefab != null) dish = Instantiate(order.Dish.platePrefab, content, false).transform;
                else dish = PropFactory.BuildDish(order.Dish.propKey, content);
                dish.localPosition = Vector3.zero;

                if (order.Garnished)
                {
                    var topper = PropFactory.BuildGarnishTopper(content);
                    topper.localPosition = new Vector3(0.2f, 0.03f, -0.14f);
                    topper.localScale = Vector3.one * 0.8f;
                }
            }
            else
            {
                PropFactory.BuildPlate(content);
                int placed = 0;
                for (int i = 0; i < order.StepIndex; i++)
                {
                    var step = order.Dish.steps[i];
                    if (step == null || step.kind != StationKind.Ingredient) continue;

                    Transform item;
                    if (step.itemPrefab != null) item = Instantiate(step.itemPrefab, content, false).transform;
                    else item = PropFactory.BuildItem(step.propKey, content);

                    // First item in the middle, the rest fanned around and stacked slightly.
                    float angle = placed * 2.2f;
                    float radius = placed == 0 ? 0f : 0.1f;
                    item.localPosition = new Vector3(Mathf.Cos(angle) * radius, 0.025f + placed * 0.05f, Mathf.Sin(angle) * radius);
                    item.localEulerAngles = new Vector3(0f, placed * 47f, 0f);
                    item.localScale = Vector3.one * 0.8f;
                    placed++;
                }
            }

            if (readyGlow != null) readyGlow.SetActive(order.PrepComplete);
            if (celebrate) Fx.PopIn(content, 0.28f);
        }

        /// <summary>Cosmetic: an ingredient hops from its station onto the plate.</summary>
        public void FlyItemFrom(KitchenStation station)
        {
            if (station == null || station.definition == null || SaveSystem.ReduceMotion) return;
            Transform item = station.definition.itemPrefab != null
                ? Instantiate(station.definition.itemPrefab).transform
                : PropFactory.BuildItem(station.definition.propKey, null);
            item.position = station.workPoint != null ? station.workPoint.position : station.transform.position;
            item.localScale = Vector3.one * 0.8f;
            var go = item.gameObject;
            Vector3 target = content != null ? content.position + Vector3.up * 0.1f : Anchor.position;
            Fx.Arc(item, target, 0.7f, 0.22f, () => Destroy(go));
        }

        /// <summary>Moves the plate onto a cooker while it works.</summary>
        public void SendTo(KitchenStation station)
        {
            if (content == null || station == null) return;
            away = true;
            Vector3 target = station.workPoint != null ? station.workPoint.position : station.transform.position;
            if (SaveSystem.ReduceMotion) content.position = target;
            else Fx.Arc(content, target, 0.5f, 0.25f);
        }

        public void Punch()
        {
            if (content != null) Fx.Punch(content, 0.18f, 0.25f);
        }

        /// <summary>Hands the plate to the caller (for the serve animation) and empties the tray.</summary>
        public Transform TakeDish()
        {
            var dish = content;
            content = null;
            away = false;
            if (readyGlow != null) readyGlow.SetActive(false);
            if (dish != null) dish.SetParent(null, true);
            return dish;
        }

        public void Clear()
        {
            if (content != null) Destroy(content.gameObject);
            content = null;
            away = false;
            if (readyGlow != null) readyGlow.SetActive(false);
        }

        public bool PlateIsAway => away;
        public Vector3 PlatePosition => content != null ? content.position : Anchor.position;
    }
}
