using System;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Base for the changing, per-object data of one game object (a vein's remaining ore, a worker's fatigue ...).
    /// It stores WHICH config it came from as a key (DefinitionId), never a copy of the config numbers it does not change.
    /// Config assets are read-only; all changes during play happen here (PROJECT_STRUCTURE 4.6).
    /// (플레이 중 바뀌는 개체 상태의 공통 틀: 고유 ID + 출처 설정 카드 키)
    /// </summary>
    public abstract class EntityState
    {
        protected EntityState(GameId id, string definitionId)
        {
            if (!id.IsValid)
            {
                throw new ArgumentException("State needs a valid id, got " + id + ".", nameof(id));
            }
            if (string.IsNullOrWhiteSpace(definitionId))
            {
                throw new ArgumentException("State needs the key of the definition it was created from.", nameof(definitionId));
            }

            Id = id;
            DefinitionId = definitionId;
        }

        /// <summary>Unique id of this object. Never changes.</summary>
        public GameId Id { get; }

        /// <summary>Key of the config asset (GameDefinition.DefinitionId) this object was created from.</summary>
        public string DefinitionId { get; }

        public override string ToString() => GetType().Name + "(" + Id + ", " + DefinitionId + ")";
    }
}
