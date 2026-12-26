using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrecuenciaKynx.UI
{
    /// <summary>
    /// Anima un botón del menú: entra deslizándose, crece con el ratón encima y el texto se hunde al pulsarlo.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MenuButtonAnimation : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [Header("Entrada")]
        [Tooltip("Segundos que espera antes de entrar. Súbelo botón a botón para que salgan en cascada.")]
        [SerializeField] private float delay;
        [SerializeField] private float enterTime = 0.35f;
        [Tooltip("Desde cuánto a la izquierda entra.")]
        [SerializeField] private float enterDistance = 80f;

        [Header("Ratón encima")]
        [SerializeField] private float hoverScale = 1.1f;
        [SerializeField] private Color hoverColor = new Color(1f, 0.75f, 0.25f);

        [Header("Pulsado")]
        [SerializeField] private float pressedTextScale = 0.85f;

        [SerializeField] private float speed = 16f;

        private RectTransform rect;
        private CanvasGroup group;
        private Graphic label;
        private Vector2 restPosition;
        private Color restColor;
        private float clock;
        private bool hovered;
        private bool selected;
        private bool pressed;

        private void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            label = transform.GetChild(0).GetComponent<Graphic>(); // El texto; la pausa no usa TMP.
            restPosition = rect.anchoredPosition;
            restColor = label.color;
        }

        private void OnEnable()
        {
            clock = 0f;
            hovered = selected = pressed = false;
            Pose(1f);
        }

        private void Update()
        {
            // Con tope: el tirón de cargar la escena se saltaría la entrada.
            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            clock += delta;
            Pose(1f - Mathf.Exp(-speed * delta));
        }

        private void Pose(float blend)
        {
            float missing = 1f - Mathf.Clamp01((clock - delay) / enterTime);
            missing *= missing * missing;
            rect.anchoredPosition = restPosition + Vector2.left * (enterDistance * missing);
            group.alpha = 1f - missing;

            // Al pulsar solo encoge el texto: si encogiera el botón, un clic en el borde se perdería.
            bool lit = hovered || selected;
            rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one * (lit ? hoverScale : 1f), blend);
            label.color = Color.Lerp(label.color, lit ? hoverColor : restColor, blend);
            label.rectTransform.localScale =
                Vector3.Lerp(label.rectTransform.localScale, Vector3.one * (pressed ? pressedTextScale : 1f), blend);
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        public void OnPointerExit(PointerEventData eventData) => hovered = false;
        public void OnPointerDown(PointerEventData eventData) => pressed = true;
        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        // Solo si se llega con teclado o mando: con el ratón, el botón se quedaría encendido tras el clic.
        public void OnSelect(BaseEventData eventData) => selected = eventData is AxisEventData;
        public void OnDeselect(BaseEventData eventData) => selected = false;
    }
}
