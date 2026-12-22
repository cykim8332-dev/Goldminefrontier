using GoldMineFrontier.AI;

namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// Shows a fighter's combat on its person (STEP 117): lying while down, shooting while attacking, otherwise moving, a flinch
    /// whenever its health drops and a muzzle flash for each attack that lands. It only reads the combat data, so turning the look off changes no fight.
    /// (전투 겉모습: 쓰러짐·사격·이동 동작, 체력이 줄면 움찔, 공격마다 총구 불꽃 — 전투 데이터는 읽기만)
    /// </summary>
    public sealed class CombatLook
    {
        private readonly CharacterAction _attack;
        private int _lastHealth = -1;
        private long _lastShot = -1;

        /// <param name="attack">The attack this fighter shows (a guard's rifle, a thief's revolver).</param>
        public CombatLook(CharacterAction attack)
        {
            _attack = attack;
        }

        /// <summary>The action to show for a fighter that is <paramref name="lying"/> or in <paramref name="state"/>.</summary>
        public static CharacterAction ActionFor(bool lying, CombatState state, CharacterAction attack) =>
            lying ? CharacterAction.Down : state == CombatState.Attacking ? attack : CharacterAction.Move;

        /// <summary>Updates the person from the fighter (null: no combat data, only lying counts).</summary>
        public void Show(CharacterMotion motion, CombatUnit unit, bool lying)
        {
            if (motion == null)
            {
                return;
            }
            motion.SetAction(ActionFor(lying, unit != null ? unit.State : CombatState.Idle, _attack));
            if (unit == null)
            {
                return;
            }
            if (_lastHealth >= 0 && unit.Health < _lastHealth && unit.Health > 0 && !lying)
            {
                motion.PlayHit();
            }
            _lastHealth = unit.Health;
            if (_lastShot >= 0 && unit.LastAttackKey != _lastShot)
            {
                motion.PlayShot();                  // each landed attack is one shot
            }
            _lastShot = unit.LastAttackKey;
        }
    }
}
