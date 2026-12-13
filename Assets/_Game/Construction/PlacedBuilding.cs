using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// Marks a building object in the scene with its card (STEP 090). At game start the construction system adds every placed building
    /// to the building list — the grid cell from the object's position and the facing from its turn — and gives it its id (also on the
    /// object's <see cref="SelectableObject"/>). Buildings built during play get it from STEP 094.
    /// (장면의 건물 표시표: 건물 카드 연결, 시작 때 건물 목록에 등록되고 ID를 받음)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlacedBuilding : MonoBehaviour
    {
        [Tooltip("The building card of this building.")]
        [SerializeField] private BuildingDefinition _card;

        public BuildingDefinition Card => _card;

        /// <summary>The building's id once it is on the building list (None before).</summary>
        public GameId Id { get; private set; }

        /// <summary>The facing from the object's turn (nearest quarter turn).</summary>
        public BuildingRotation Rotation => BuildingFootprint.FromDegrees(transform.eulerAngles.y);

        /// <summary>The lower-left grid cell from the object's position and the turned card size.</summary>
        public Vector2Int OriginCell
        {
            get
            {
                Vector2Int size = _card != null ? BuildingFootprint.Size(_card.FootprintCells, Rotation) : Vector2Int.one;
                Vector3 p = transform.position;
                return BuildingFootprint.OriginCellAt(new Vector2(p.x, p.z), size);
            }
        }

        /// <summary>Sets the card (scene set-up tools and tests).</summary>
        public void Configure(BuildingDefinition card) => _card = card;

        // The scene was loaded again while the construction system kept running (it lives on the GameBootstrap): find this building on
        // the list by card and cell and take its id.
        private void Start()
        {
            if (!Id.IsValid && ConstructionSystem.Current != null)
            {
                ConstructionSystem.Current.Bind(this);
            }
        }

        private void OnDestroy()
        {
            ConstructionSystem.Current?.Unbind(this);
        }

        internal void SetId(GameId id)
        {
            Id = id;
            SelectableObject selectable = GetComponent<SelectableObject>();
            if (selectable != null)
            {
                selectable.SetId(id);
            }
        }
    }
}
