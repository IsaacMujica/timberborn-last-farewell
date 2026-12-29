using System;
using System.Linq;
using Timberborn.BaseComponentSystem;
using Timberborn.BehaviorSystem;
using Timberborn.BuildingsNavigation;
using Timberborn.CharacterModelSystem;
using Timberborn.Characters;
using Timberborn.EnterableSystem;
using Timberborn.Navigation;
using Timberborn.WalkingSystem;
using Timberborn.WorkSystem;
using UnityEngine;

namespace LastFarewell
{
    /// <summary>What our two jobs share: walking somewhere with the stock movements, and an animation while at work.</summary>
    public abstract class WalkingJob : WorkplaceBehavior
    {
        private const float ReachedDistance = .8f; // less than one level, so nobody reaches through a floor
        private const int MaxTries = 4;

        private int _tries;
        private bool _walking;
        private CharacterAnimator _animated;
        private string _animation;

        protected enum Walk { Going, Arrived, Impossible }

        /// <summary>Call before the first step of a walk.</summary>
        protected void NewWalk(bool alreadyWalking = false)
        {
            _tries = 0;
            _walking = alreadyWalking;
        }

        /// <summary>Straight to a spot. Asked again when the walk ends, because the spot may have moved in the meantime.</summary>
        protected Walk WalkTo(BehaviorAgent agent, Vector3 place, out Decision decision)
        {
            HasArrived(agent);
            decision = default;
            if (IsNear(agent, place)) return Walk.Arrived;
            var walk = agent.GetComponent<WalkToPositionExecutor>();
            return Start(++_tries > MaxTries ? ExecutorStatus.Failure : walk.Launch(place), walk, out decision);
        }

        /// <summary>To the entrance of a building.</summary>
        protected Walk WalkTo(BehaviorAgent agent, Accessible entrance, out Decision decision)
        {
            decision = default;
            if (HasArrived(agent)) return Walk.Arrived;
            var walk = agent.GetComponent<WalkToAccessibleExecutor>();
            return Start(++_tries > MaxTries ? ExecutorStatus.Failure : walk.Launch(entrance), walk, out decision);
        }

        /// <summary>Shows the worker at work until the next call. Null ends it.</summary>
        protected void Animate(BaseComponent worker, string animation)
        {
            var animator = worker && animation != null ? worker.GetComponent<CharacterAnimator>() : null;
            if (animator == _animated && animation == _animation) return;
            if (_animated)
            {
                _animated.GetComponent<Character>().Died -= OnAnimatedDied;
                if (_animated.HasParameter(_animation)) _animated.SetBool(_animation, false);
            }

            _animated = animator;
            _animation = animation;
            if (!_animated) return;
            _animated.GetComponent<Character>().Died += OnAnimatedDied;
            if (_animated.HasParameter(_animation)) _animated.SetBool(_animation, true);
        }

        protected static bool IsAtIt<T>(Worker worker) where T : WalkingJob =>
            worker && worker.Enabled && worker.GetComponent<BehaviorManager>().IsRunningBehavior<T>();

        protected Transform Child(string name) =>
            GameObject.GetComponentsInChildren<Transform>(true).First(child => child.name == name);

        private Walk Start(ExecutorStatus status, IExecutor walk, out Decision decision)
        {
            decision = default;
            if (status == ExecutorStatus.Success) return Walk.Arrived;
            if (status == ExecutorStatus.Failure) return Walk.Impossible;
            _walking = true;
            decision = Decision.ReturnWhenFinished(walk);
            return Walk.Going;
        }

        /// <summary>True once after a walk that reached its end. The walking executors tell the behavior nothing, so this asks the walker.</summary>
        private bool HasArrived(BehaviorAgent agent)
        {
            var walked = _walking;
            _walking = false;
            var walker = agent.GetComponent<Walker>();
            return walked && walker.CurrentDestinationReachable && walker.Stopped();
        }

        private void OnAnimatedDied(object sender, EventArgs e) => Animate(null, null);

        private static bool IsNear(BehaviorAgent agent, Vector3 place) =>
            !agent.GetComponent<Enterer>().IsInside && Vector3.Distance(agent.Transform.position, place) < ReachedDistance;
    }
}
