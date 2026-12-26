using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Data.Models;
using Lutra.Core.Localization;

namespace Lutra.Features.Notifications
{
    /// <summary>
    /// Tarjeta de una notificación. La misma clase sirve para las normales y las ancladas
    /// ("Importante"): las ancladas usan otro prefab con el botón de acción visible.
    /// La papelera borra la notificación sin confirmar (no son importantes); no aparece en las que
    /// no se pueden borrar (AppNotification.CanBeDismissed: el WHO-5 pendiente).
    /// </summary>
    public class NotificationCard : MonoBehaviour
    {
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _bodyLabel;
        [SerializeField] private TextMeshProUGUI _timeLabel;
        [Tooltip("Punto de no leída. Opcional.")]
        [SerializeField] private GameObject      _unreadDot;
        [Tooltip("Botón de acción (p. ej. \"Completar\"). Opcional; se oculta si no hay acción.")]
        [SerializeField] private Button          _actionButton;
        [SerializeField] private TextMeshProUGUI _actionLabel;
        [Tooltip("Papelera. Opcional.")]
        [SerializeField] private Button          _deleteButton;

        public Action<AppNotification>                   OnActionClicked;
        public Action<NotificationCard, AppNotification> OnDeleteClicked;

        private AppNotification _notification;

        private void Awake()
        {
            _actionButton?.onClick.AddListener(() => OnActionClicked?.Invoke(_notification));
            _deleteButton?.onClick.AddListener(_onDeleteClicked);
        }

        private void OnDestroy()
        {
            _actionButton?.onClick.RemoveAllListeners();
            _deleteButton?.onClick.RemoveAllListeners();
        }

        private void _onDeleteClicked()
        {
            if (_notification == null || !_notification.CanBeDismissed) return;
            if (_deleteButton != null) _deleteButton.interactable = false;   // evita el doble toque
            OnDeleteClicked?.Invoke(this, _notification);
        }

        /// <param name="icon">null = mantener el icono del prefab.</param>
        /// <param name="actionText">null = sin botón de acción.</param>
        public void Setup(AppNotification notification, Sprite icon, string timeText, string actionText)
        {
            _notification = notification;

            if (_icon != null && icon != null) _icon.sprite = icon;
            if (_titleLabel != null) _titleLabel.text = StoredText.Render(notification.Title) ?? string.Empty;
            if (_bodyLabel  != null) _bodyLabel.text  = StoredText.Render(notification.Body)  ?? string.Empty;
            if (_timeLabel  != null) _timeLabel.text  = timeText ?? string.Empty;

            if (_unreadDot != null)
                _unreadDot.SetActive(!notification.IsRead && !notification.IsPinned);

            if (_actionButton != null)
                _actionButton.gameObject.SetActive(!string.IsNullOrEmpty(actionText));
            if (_actionLabel != null && !string.IsNullOrEmpty(actionText))
                _actionLabel.text = actionText;

            if (_deleteButton != null)
            {
                _deleteButton.gameObject.SetActive(notification.CanBeDismissed);
                _deleteButton.interactable = true;
            }
        }
    }
}
