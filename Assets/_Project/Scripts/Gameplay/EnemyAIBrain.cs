using UnityEngine;
using WindyHills.Systems;

namespace WindyHills.Gameplay
{
    [RequireComponent(typeof(CharacterMotor2D), typeof(CombatController), typeof(HealthSystem))]
    public class EnemyAIBrain : MonoBehaviour
    {
        public enum EnemyAction
        {
            Idle,
            MoveLeft,
            MoveRight,
            Jump,
            CastShadowBolt,
            PlaceSealTrap,
            TriggerShockwave
        }

        [Header("Referanslar")]
        [SerializeField] private Transform playerTarget;
        [SerializeField] private ArenaHUD arenaHud;

        [Header("Karar Ayarları")]
        [SerializeField] private float decisionInterval = 0.2f;
        [SerializeField] private float meleeRange = 2.3f;
        [SerializeField] private float preferredRange = 6.0f;

        private CharacterMotor2D _motor;
        private CombatController _combat;
        private HealthSystem _health;
        private float _nextDecisionTime;
        private float _currentMoveDir;

        private void Awake()
        {
            _motor = GetComponent<CharacterMotor2D>();
            _combat = GetComponent<CombatController>();
            _health = GetComponent<HealthSystem>();
        }

        private void Start()
        {
            string modeText = GameSessionConfig.SelectedMode == AITrainingMode.Pretrained
                ? "Ön Eğitimli"
                : "Eğitimsiz";
            float initialEpsilon = GameSessionConfig.SelectedMode == AITrainingMode.Pretrained ? 0.15f : 1.0f;

            if (arenaHud != null)
            {
                arenaHud.UpdateAITelemetry(initialEpsilon, modeText);
            }
        }

        private void Update()
        {
            if (Time.timeScale == 0f || _health.IsDead || playerTarget == null)
            {
                _motor.SetMoveInput(0f);
                return;
            }

            if (Time.time >= _nextDecisionTime)
            {
                _nextDecisionTime = Time.time + decisionInterval;
                EnemyAction action = DecideAction();
                ExecuteAction(action);
            }

            _motor.SetMoveInput(_currentMoveDir);
        }

        // Üye 2'nin Q-Learning / RL ajanı bağlandığında karar buradan dönecek
        private EnemyAction DecideAction()
        {
            Vector2 delta = playerTarget.position - transform.position;
            float absX = Mathf.Abs(delta.x);
            float dirToPlayer = Mathf.Sign(delta.x);

            // Çok yakınsa şok dalgası veya tuzak dene
            if (absX <= meleeRange)
            {
                if (_combat.IsShockwaveReady) return EnemyAction.TriggerShockwave;
                if (_combat.IsTrapReady) return EnemyAction.PlaceSealTrap;
            }

            // Oyuncu yukarıdaysa zıplamayı dene
            if (delta.y > 1.5f && Random.value < 0.35f)
            {
                return EnemyAction.Jump;
            }

            // Menzildeyse ve mermi hazırsa ateş et (önce oyuncuya dön)
            if (absX <= preferredRange && _combat.IsBoltReady && Mathf.Approximately(_motor.FacingDirection, dirToPlayer))
            {
                return EnemyAction.CastShadowBolt;
            }

            // Oyuncuya yaklaş
            return dirToPlayer < 0f ? EnemyAction.MoveLeft : EnemyAction.MoveRight;
        }

        public void ExecuteAction(EnemyAction action)
        {
            switch (action)
            {
                case EnemyAction.Idle:
                    _currentMoveDir = 0f;
                    break;
                case EnemyAction.MoveLeft:
                    _currentMoveDir = -1f;
                    break;
                case EnemyAction.MoveRight:
                    _currentMoveDir = 1f;
                    break;
                case EnemyAction.Jump:
                    _motor.RequestJump();
                    break;
                case EnemyAction.CastShadowBolt:
                    _currentMoveDir = 0f;
                    _combat.TryCastShadowBolt();
                    break;
                case EnemyAction.PlaceSealTrap:
                    _combat.TryPlaceSealTrap();
                    break;
                case EnemyAction.TriggerShockwave:
                    _combat.TryTriggerShockwave();
                    break;
            }
        }
    }
}