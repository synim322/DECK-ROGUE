using System.Collections.Generic;

namespace DeckRogue.Core.Meta
{
    public enum WalkActor
    {
        Dj = 0,
        Dog = 1
    }

    /// <summary>
    /// One obstacle on the alley. Distance 1 is far. Distance 0 is on the player.
    /// </summary>
    public readonly struct WalkHazard
    {
        public WalkHazard(int lane, WalkActor actor, float distance)
        {
            Lane = lane;
            Actor = actor;
            Distance = distance;
        }

        public int Lane { get; }

        public WalkActor Actor { get; }

        public float Distance { get; }
    }

    /// <summary>
    /// Headless alley walk. Three lanes, DJ and dog, hazards scrolling toward distance 0.
    /// A spare leash shrinks the hit window. The sim does not know about Unity.
    /// </summary>
    public sealed class WalkRun
    {
        public const float DurationSeconds = 30f;
        public const int LaneCount = 3;

        private const float FirstSpawnAt = 1.1f;
        private const float BaseScroll = 0.42f;
        private const float ScrollCap = 1.05f;
        private const float BaseInterval = 1.4f;
        private const float MinInterval = 0.62f;
        private const float BareHitDistance = 0.07f;
        private const float LeashHitDistance = 0.045f;

        private readonly bool _spareLeash;
        private readonly List<ActiveHazard> _hazards;
        private int _djLane;
        private int _dogLane;
        private float _elapsed;
        private bool _crashed;
        private bool _cleared;
        private bool _running;
        private float _nextSpawnAt;
        private WalkActor _nextActor;
        private uint _rng;

        public WalkRun(int level, int seed)
            : this(level, seed, false)
        {
        }

        public WalkRun(int level, int seed, bool spareLeash)
        {
            Level = level < 1 ? 1 : level;
            _spareLeash = spareLeash;
            _djLane = 1;
            _dogLane = 1;
            _running = true;
            _nextSpawnAt = FirstSpawnAt;
            _nextActor = WalkActor.Dj;
            _rng = (uint)seed;
            if (_rng == 0u)
                _rng = 0x6D2B79F5u;
            _hazards = new List<ActiveHazard>(4);
        }

        public int Level { get; }

        public int DjLane
        {
            get { return _djLane; }
        }

        public int DogLane
        {
            get { return _dogLane; }
        }

        public float Elapsed
        {
            get { return _elapsed; }
        }

        public bool Crashed
        {
            get { return _crashed; }
        }

        public bool Cleared
        {
            get { return _cleared; }
        }

        public bool Running
        {
            get { return _running; }
        }

        public float ScrollSpeed
        {
            get
            {
                float speed = BaseScroll * (1f + 0.08f * (Level - 1));
                if (speed > ScrollCap)
                    return ScrollCap;
                return speed;
            }
        }

        public void NudgeDj(int delta)
        {
            if (!_running)
                return;
            _djLane = ClampLane(_djLane + delta);
        }

        public void NudgeDog(int delta)
        {
            if (!_running)
                return;
            _dogLane = ClampLane(_dogLane + delta);
        }

        public void Tick(float dt)
        {
            if (!_running || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt))
                return;

            _elapsed += dt;
            if (_elapsed >= DurationSeconds)
            {
                _elapsed = DurationSeconds;
                _cleared = true;
                _running = false;
                return;
            }

            float step = ScrollSpeed * dt;
            float hit = _spareLeash ? LeashHitDistance : BareHitDistance;
            for (int i = _hazards.Count - 1; i >= 0; i--)
            {
                ActiveHazard hazard = _hazards[i];
                hazard.Distance -= step;
                int actorLane = hazard.Actor == WalkActor.Dj ? _djLane : _dogLane;
                if (hazard.Distance <= hit && hazard.Lane == actorLane)
                {
                    _hazards[i] = hazard;
                    _crashed = true;
                    _cleared = false;
                    _running = false;
                    return;
                }

                if (hazard.Distance < 0f)
                {
                    _hazards.RemoveAt(i);
                    continue;
                }

                _hazards[i] = hazard;
            }

            TrySpawn();
        }

        public int CopyHazards(WalkHazard[] destination)
        {
            if (destination == null || destination.Length == 0)
                return 0;

            int count = _hazards.Count;
            if (count > destination.Length)
                count = destination.Length;
            for (int i = 0; i < count; i++)
            {
                ActiveHazard hazard = _hazards[i];
                destination[i] = new WalkHazard(hazard.Lane, hazard.Actor, hazard.Distance);
            }

            return count;
        }

        private void TrySpawn()
        {
            int guard = 0;
            while (_elapsed >= _nextSpawnAt && guard < 8)
            {
                guard++;
                if (HasActive(_nextActor))
                    return;

                _hazards.Add(new ActiveHazard
                {
                    Lane = NextLane(),
                    Actor = _nextActor,
                    Distance = 1f
                });
                _nextActor = _nextActor == WalkActor.Dj ? WalkActor.Dog : WalkActor.Dj;
                _nextSpawnAt += SpawnInterval();
            }
        }

        private bool HasActive(WalkActor actor)
        {
            for (int i = 0; i < _hazards.Count; i++)
            {
                if (_hazards[i].Actor == actor)
                    return true;
            }

            return false;
        }

        private float SpawnInterval()
        {
            float interval = BaseInterval - 0.06f * (Level - 1);
            if (interval < MinInterval)
                return MinInterval;
            return interval;
        }

        private int NextLane()
        {
            uint x = _rng;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            if (x == 0u)
                x = 0x6D2B79F5u;
            _rng = x;
            return (int)(x % (uint)LaneCount);
        }

        private static int ClampLane(int lane)
        {
            if (lane < 0)
                return 0;
            if (lane >= LaneCount)
                return LaneCount - 1;
            return lane;
        }

        private struct ActiveHazard
        {
            public int Lane;
            public WalkActor Actor;
            public float Distance;
        }
    }
}
