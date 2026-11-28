using System;
using UnityEngine;

namespace HKPracticeTool
{
    public static class FlyCommand
    {
        private static bool _flying = false;
        private static bool _gravityCached = false;
        private static float _baseGravity = 0.79f;
        private const float FLY_SPEED = 14f;

        public static void Toggle()
        {
            HeroController hc = HeroController.instance;
            if (hc == null)
            {
                Logger.Log("[Fly] HeroController is null");
                return;
            }

            Rigidbody2D rb = hc.GetComponent<Rigidbody2D>();
            if (rb != null && !_gravityCached)
            {
                _baseGravity = rb.gravityScale;
                _gravityCached = true;
            }

            _flying = !_flying;

            if (!_flying)
            {
                if (rb != null) rb.gravityScale = _baseGravity;
                hc.cState.falling = false;
                Logger.Log("[Fly] Flight OFF");
            }
            else
            {
                if (rb != null) rb.gravityScale = 0f;
                Logger.Log("[Fly] Flight ON");
            }
        }

        public static void Update()
        {
            if (!_flying) return;

            HeroController hc = HeroController.instance;
            if (hc == null) return;

            Rigidbody2D rb = hc.GetComponent<Rigidbody2D>();
            if (rb == null) return;

            rb.gravityScale = 0f;

            float vx = 0f;
            float vy = 0f;
            if (InputHandler.Instance != null && InputHandler.Instance.inputActions != null)
            {
                HeroActions act = InputHandler.Instance.inputActions;
                if (act.left.IsPressed)  vx -= FLY_SPEED;
                if (act.right.IsPressed) vx += FLY_SPEED;
                if (act.up.IsPressed)    vy += FLY_SPEED;
                if (act.down.IsPressed)  vy -= FLY_SPEED;
            }

            rb.velocity = new Vector2(vx, vy);

            if (vx > 0.1f && !hc.cState.facingRight)
                hc.FaceRight();
            else if (vx < -0.1f && hc.cState.facingRight)
                hc.FaceLeft();

            hc.cState.onGround = false;
            hc.cState.falling = true;

            tk2dSpriteAnimator anim = hc.GetComponent<tk2dSpriteAnimator>();
            if (anim != null && !anim.IsPlaying("Fall"))
            {
                anim.Play("Fall");
            }
        }
    }
}
