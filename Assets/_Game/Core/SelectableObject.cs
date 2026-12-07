using UnityEngine;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Marks a world object the player can tap to select (STEP 036): facility, ore vein, worker, equipment.
    /// Put it on the object's root; its colliders (on the root or children) must be on the "Selectable" layer.
    /// Lives in Core so domain code (Construction, Workers ...) can add it to objects it creates without referencing UI.
    /// The UI only reads it. <see cref="Id"/> is set by the owning system once the object has a runtime state.
    /// (탭해서 고를 수 있는 물체 표시표: 종류·이름·ID. 충돌체는 Selectable 레이어에 둔다)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectableObject : MonoBehaviour
    {
        /// <summary>Layer name for colliders that can be tapped (ProjectSettings → Tags and Layers, layer 8).</summary>
        public const string LayerName = "Selectable";

        [Tooltip("What this is: Building (facility), OreVein, Worker (miner), Equipment (vehicle).")]
        [SerializeField] private EntityKind _kind = EntityKind.Building;

        [Tooltip("Name shown to the player (temporary until real data is connected).")]
        [SerializeField] private string _displayName = "";

        /// <summary>What kind of object this is (used to tell miners from facilities).</summary>
        public EntityKind Kind => _kind;

        /// <summary>Player-facing name; falls back to the object name.</summary>
        public string DisplayName => string.IsNullOrEmpty(_displayName) ? name : _displayName;

        /// <summary>Runtime id of the object's state (None until a domain system connects it).</summary>
        public GameId Id { get; private set; }

        /// <summary>Layer index of <see cref="LayerName"/>, or -1 if the layer is missing from the project settings.</summary>
        public static int Layer => LayerMask.NameToLayer(LayerName);

        /// <summary>Called by the owning system when it creates or loads the object's state.</summary>
        public void SetId(GameId id)
        {
            Id = id;
        }

        /// <summary>Sets kind and name, for objects created from code (and tests).</summary>
        public void Configure(EntityKind kind, string displayName)
        {
            _kind = kind;
            _displayName = displayName;
        }
    }
}
