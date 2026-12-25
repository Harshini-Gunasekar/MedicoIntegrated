using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Booking.Services
{
    public class ToastService
    {
        private readonly object _lock = new();
        private readonly List<ToastMessage> _toasts = new();
        private readonly NavigationManager _navigationManager;

        public event Action? OnShow;

        public ToastService(NavigationManager navigationManager)
        {
            _navigationManager = navigationManager;
        }

        public List<ToastMessage> Toasts
        {
            get
            {
                lock (_lock)
                {
                    return _toasts.ToList();
                }
            }
        }

        public void ShowError(string message)
        {
            if (IsOpOrIpPortalPage())
            {
                ShowToast(NormalizePortalWarningMessage(message), "warning");
                return;
            }

            ShowToast(message, "error");
        }
        public void ShowSuccess(string message) => ShowToast(message, "success");
        public void ShowWarning(string message) => ShowToast(IsOpOrIpPortalPage() ? NormalizePortalWarningMessage(message) : message, "warning");
        public void ShowInfo(string message) => ShowToast(message, "info");

        private bool IsOpOrIpPortalPage()
        {
            var path = new Uri(_navigationManager.Uri).AbsolutePath.TrimEnd('/').ToLowerInvariant();

            return path == "/op-dashboard"
                || path == "/booking/reception"
                || path == "/booking/outpatient"
                || path == "/op-token-display"
                || path == "/optoken-display"
                || path == "/slots"
                || path == "/slot-master"
                || path == "/patientmaster"
                || path == "/country-master"
                || path == "/state-master"
                || path == "/city-master"
                || path == "/area-master"
                || path == "/service-type-master"
                || path == "/op-status-master"
                || path == "/ip-dashboard"
                || path == "/booking/ip-registration"
                || path == "/bill-details"
                || path == "/booking/available-beds"
                || path == "/bed-transfers"
                || path == "/bed-transfer-master"
                || path == "/discharge-summary"
                || path == "/ip/nurse-notes"
                || path == "/beds"
                || path == "/bed-master"
                || path == "/wards"
                || path == "/ward-master"
                || path == "/room-types"
                || path == "/room-type-master"
                || path == "/floors"
                || path == "/floor-master"
                || path == "/blocks"
                || path == "/block-master"
                || path == "/nurses"
                || path == "/nurse-master"
                || path == "/io-particulars"
                || path == "/io-particulars-master"
                || path == "/service-names"
                || path == "/service-name-master"
                || path == "/schedule-types"
                || path == "/schedule-type-master"
                || path == "/summary-templates"
                || path == "/discharge-template-master";
        }

        private static string NormalizePortalWarningMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return message;
            }

            var lowerMessage = message.ToLowerInvariant();
            var asksForDoctor = lowerMessage.Contains("doctor")
                && (lowerMessage.Contains("please select")
                    || lowerMessage.Contains("select a")
                    || lowerMessage.Contains("select the")
                    || lowerMessage.Contains("required"));

            return asksForDoctor ? "Please select the doctor" : message;
        }

        public void Success(string message) => ShowSuccess(message);
        public void Error(string message) => ShowError(message);
        public void Warning(string message) => ShowWarning(message);
        public void Info(string message) => ShowInfo(message);

        public void Remove(ToastMessage toast) => RemoveToast(toast);

        public void RemoveToast(ToastMessage toast)
        {
            if (toast == null) return;
            bool removed = false;
            lock (_lock)
            {
                removed = _toasts.Remove(toast);
                if (!removed)
                {
                    var match = _toasts.FirstOrDefault(t => t.Id == toast.Id);
                    if (match != null)
                    {
                        removed = _toasts.Remove(match);
                    }
                }
            }

            if (removed)
            {
                OnShow?.Invoke();
            }
        }

        private void ShowToast(string message, string type)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            ToastMessage toast;
            lock (_lock)
            {
                // Prevent duplicate notifications if already displaying the exact same message
                if (_toasts.Any(t => string.Equals(t.Message, message, StringComparison.OrdinalIgnoreCase)))
                {
                    return;
                }

                // Clear any existing notifications so no more than one notification is active at a time
                _toasts.Clear();

                toast = new ToastMessage { Message = message, Type = type };
                _toasts.Add(toast);
            }

            OnShow?.Invoke();

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(4500);
                    RemoveToast(toast);
                }
                catch { }
            });
        }
    }

    public class ToastMessage
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Message { get; set; } = "";
        public string Type { get; set; } = "error";
    }
}
