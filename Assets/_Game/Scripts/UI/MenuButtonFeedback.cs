using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TuanziArena
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField, Range(1f, 1.15f)] private float hoverScale = 1.045f;
        [SerializeField, Range(.8f, 1f)] private float pressedScale = .96f;
        [SerializeField, Min(1f)] private float responseSpeed = 16f;
        private Button button;
        private Vector3 restScale;
        private bool hovered, selected, pressed;

        private void Awake() { button = GetComponent<Button>(); restScale = transform.localScale; }
        private void Update()
        {
            float scale = !button.IsInteractable() ? 1f : pressed ? pressedScale : hovered || selected ? hoverScale : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, restScale * scale, 1f - Mathf.Exp(-responseSpeed * Time.unscaledDeltaTime));
        }
        public void OnPointerEnter(PointerEventData data) => hovered = true;
        public void OnPointerExit(PointerEventData data) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) pressed = true; }
        public void OnPointerUp(PointerEventData data) => pressed = false;
        public void OnSelect(BaseEventData data) => selected = true;
        public void OnDeselect(BaseEventData data) { selected = false; pressed = false; }
        private void OnDisable() { hovered = selected = pressed = false; transform.localScale = restScale; }
    }
}
