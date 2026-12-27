using System;
using ProjectTroll.Gameplay;
using ProjectTroll.Player;
using UnityEngine;

namespace ProjectTroll.Traps
{
    public enum TrapState
    {
        /// <summary>Armed and waiting to be fired.</summary>
        Dormant,
        /// <summary>Fired; counting down the warning time (triggerDelay).</summary>
        Triggered,
        /// <summary>Doing its thing (spikes out, floor gone, block falling...).</summary>
        Active,
        /// <summary>Finished its active time; waiting before re-arming.</summary>
        Cooldown,
        /// <summary>Done for this attempt; stays like this until the level resets.</summary>
        Spent,
    }

    /// <summary>
    /// Base class for every trap. Owns the lifecycle
    ///   Dormant → Triggered → Active → (Cooldown → Dormant | Spent)
    /// and resets to Dormant whenever the level resets (player respawn).
    ///
    /// Authoring conventions:
    /// - Subclasses implement the hooks (OnReset, OnActivated, ...) and must not declare
    ///   Start, FixedUpdate, OnEnable, OnDisable or collision/trigger messages themselves;
    ///   use OnFixedTick and OnCollision instead.
    /// - Capture the authored state in Awake; restore it in OnReset.
    /// - Never deactivate the trap's own GameObject; toggle renderers/colliders.
    /// - Timing runs in FixedUpdate so retries behave the same every attempt.
    /// </summary>
    public abstract class Trap : MonoBehaviour
    {
        [Header("Lifecycle")]
        [Tooltip("Seconds between being fired and becoming active (warning time). 0 = instant.")]
        [SerializeField] protected float triggerDelay = 0f;
        [Tooltip("Seconds the trap stays active. Negative = stays active until the level resets.")]
        [SerializeField] protected float activeDuration = -1f;
        [Tooltip("Seconds in Cooldown after the active time ends.")]
        [SerializeField] protected float cooldown = 0f;
        [Tooltip("After cooldown, return to Dormant (can fire again) instead of staying Spent.")]
        [SerializeField] protected bool rearm = false;

        [Header("Contact activation")]
        [Tooltip("Fire when the player touches this object's own collider.")]
        [SerializeField] protected bool fireOnPlayerContact = false;
        [Tooltip("Only count contact when the player is on top (e.g. stepping on a floor).")]
        [SerializeField] protected bool contactFromAboveOnly = false;

        private bool initialized;
        private Collider2D ownCollider;

        public TrapState State { get; private set; } = TrapState.Dormant;
        /// <summary>Seconds spent in the current state.</summary>
        public float StateTime { get; private set; }
        /// <summary>The player who fired the trap, if any.</summary>
        public PlayerLife Instigator { get; private set; }

        public event Action<Trap, TrapState> StateChanged;

        /// <summary>Code-driven setup (tests, procedural placement).</summary>
        public void ConfigureLifecycle(float delay, float duration, float cooldownTime, bool rearmAfter)
        {
            triggerDelay = delay;
            activeDuration = duration;
            cooldown = cooldownTime;
            rearm = rearmAfter;
        }

        public void ConfigureContact(bool onContact, bool fromAboveOnly)
        {
            fireOnPlayerContact = onContact;
            contactFromAboveOnly = fromAboveOnly;
        }

        /// <summary>Fire the trap. Ignored unless Dormant. Returns true if it fired.</summary>
        public bool Fire(PlayerLife instigator = null)
        {
            EnsureInitialized();
            if (State != TrapState.Dormant) return false;
            Instigator = instigator;
            SetState(TrapState.Triggered);
            OnTriggered();
            if (triggerDelay <= 0f) Activate();
            return true;
        }

        /// <summary>Return to the authored, Dormant state.</summary>
        public void ResetTrap()
        {
            initialized = true;
            Instigator = null;
            SetState(TrapState.Dormant);
            OnReset();
        }

        // ---- hooks for subclasses ----
        /// <summary>Restore the authored state (visuals, colliders, position).</summary>
        protected abstract void OnReset();
        /// <summary>Called when fired, before any warning delay.</summary>
        protected virtual void OnTriggered() { }
        /// <summary>Called when the warning delay ends.</summary>
        protected abstract void OnActivated();
        /// <summary>Called when a timed active period ends (activeDuration ≥ 0).</summary>
        protected virtual void OnDeactivated() { }
        /// <summary>Called every physics step after the state machine has advanced.</summary>
        protected virtual void OnFixedTick() { }
        /// <summary>Collision enter/stay (touching = true) and exit (touching = false).</summary>
        protected virtual void OnCollision(Collision2D collision, bool touching) { }

        // ---- Unity messages (do not redeclare in subclasses) ----
        private void OnEnable() => LevelReset.Reset += ResetTrap;
        private void OnDisable() => LevelReset.Reset -= ResetTrap;
        private void Start() => EnsureInitialized();

        private void FixedUpdate()
        {
            StateTime += Time.fixedDeltaTime;
            switch (State)
            {
                case TrapState.Triggered:
                    if (StateTime >= triggerDelay) Activate();
                    break;
                case TrapState.Active:
                    if (activeDuration >= 0f && StateTime >= activeDuration)
                    {
                        SetState(TrapState.Cooldown);
                        OnDeactivated();
                    }
                    break;
                case TrapState.Cooldown:
                    if (StateTime >= cooldown)
                    {
                        if (rearm) ResetTrap();
                        else SetState(TrapState.Spent);
                    }
                    break;
            }
            OnFixedTick();
        }

        private void OnCollisionEnter2D(Collision2D c) { HandleContact(c.collider); OnCollision(c, true); }
        private void OnCollisionStay2D(Collision2D c) { HandleContact(c.collider); OnCollision(c, true); }
        private void OnCollisionExit2D(Collision2D c) => OnCollision(c, false);
        private void OnTriggerEnter2D(Collider2D other) => HandleContact(other);
        private void OnTriggerStay2D(Collider2D other) => HandleContact(other);

        private void EnsureInitialized()
        {
            if (!initialized) ResetTrap();
        }

        private void Activate()
        {
            SetState(TrapState.Active);
            OnActivated();
        }

        private void SetState(TrapState next)
        {
            State = next;
            StateTime = 0f;
            StateChanged?.Invoke(this, next);
        }

        private void HandleContact(Collider2D other)
        {
            if (!fireOnPlayerContact || State != TrapState.Dormant) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;
            if (contactFromAboveOnly && !IsOnTop(other)) return;
            Fire(life);
        }

        private bool IsOnTop(Collider2D other)
        {
            if (ownCollider == null) ownCollider = GetComponent<Collider2D>();
            if (ownCollider == null) return true;
            return other.bounds.min.y >= ownCollider.bounds.max.y - 0.1f;
        }
    }
}
