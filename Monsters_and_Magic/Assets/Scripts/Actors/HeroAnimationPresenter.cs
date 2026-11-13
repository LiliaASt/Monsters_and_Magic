using UnityEngine;

/// <summary>
/// Presentation-only bridge between hero gameplay state and the sprite
/// Animator. The actor emits plain events; this component owns animation.
/// </summary>
public class HeroAnimationPresenter : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private HeroActor actor;

    private Rigidbody2D body;
    private HeroActor boundActor;
    private static readonly int IsMoving = Animator.StringToHash("IsMoving");
    private static readonly int Cast = Animator.StringToHash("Cast");
    private static readonly int CastState = Animator.StringToHash("Cast");

    public void Bind(Hero hero)
    {
        if (boundActor != null)
            boundActor.Attacked -= HandleAttacked;

        actor ??= GetComponent<HeroActor>();
        animator ??= transform.Find("Visual")?.GetComponent<Animator>();

        if (actor == null)
            return;

        boundActor = actor;
        boundActor.Attacked += HandleAttacked;

        if (animator != null && hero.Animator != null)
            animator.runtimeAnimatorController = hero.Animator;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        actor ??= GetComponent<HeroActor>();
        animator ??= transform.Find("Visual")?.GetComponent<Animator>();
    }

    private void LateUpdate()
    {
        if (animator == null)
            return;

        bool moving = body != null && body.linearVelocity.sqrMagnitude > 0.01f;
        animator.SetBool(IsMoving, moving);
    }

    private void OnDestroy()
    {
        if (boundActor != null)
            boundActor.Attacked -= HandleAttacked;
    }

    private void HandleAttacked()
    {
        if (animator == null)
            return;

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);

        if (state.shortNameHash == CastState && state.normalizedTime < 0.75f)
            return;

        animator.SetTrigger(Cast);
    }
}
