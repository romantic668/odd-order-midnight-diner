using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// The scene's "map": every spot gameplay code needs, filled in by the scene generator.
    /// Level designers can move these transforms freely; no code depends on exact coordinates.
    /// </summary>
    public class DinerLayout : MonoBehaviour
    {
        [Header("Customers")]
        [Tooltip("Standing spots at the counter, left to right. Their forward axis is where customers face.")]
        public Transform[] counterSlots = new Transform[0];
        [Tooltip("Where customers appear and disappear.")]
        public Transform doorPoint;
        [Tooltip("Walkway point between the door and the counter.")]
        public Transform aislePoint;
        [Tooltip("Dining seats. Their forward axis faces the table.")]
        public Transform[] seats = new Transform[0];
        [Tooltip("Where the surprise critic sits and watches.")]
        public Transform criticSpot;

        [Header("Kitchen")]
        public KitchenStation[] stations = new KitchenStation[0];
        public PrepTray prepTray;

        [Header("Atmosphere")]
        public DinerLighting lighting;

        public KitchenStation FindStation(StationDefinition definition)
        {
            foreach (var station in stations)
                if (station != null && station.definition == definition) return station;
            return null;
        }
    }
}
