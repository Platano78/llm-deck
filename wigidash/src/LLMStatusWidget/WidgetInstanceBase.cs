using WigiDashWidgetFramework;
using WigiDashWidgetFramework.WidgetUtility;
using System;
using System.Drawing;
using System.Windows.Controls;

namespace LLMStatusWidget
{
    /// <summary>
    /// Server status states for LLM monitoring.
    /// </summary>
    public enum ServerStatus
    {
        Offline,  // Server not responding
        Loading,  // Server responding but no model loaded
        Online    // Server responding with model loaded
    }

    /// <summary>
    /// Widget instance base class - properties and settings UI.
    /// This is a partial class - see WidgetInstance.cs for implementation.
    /// </summary>
    public partial class LLMStatusWidgetInstance : IWidgetInstance
    {
        public IWidgetObject WidgetObject { get; set; }
        public Guid Guid { get; set; }
        public WidgetSize WidgetSize { get; set; }

        public virtual UserControl GetSettingsControl()
        {
            return null;
        }

        // Events
        public event WidgetUpdatedEventHandler WidgetUpdated;

        // Settings properties
        public string ServerUrl { get; set; }
        public string OnlineImagePath { get; set; }
        public string OfflineImagePath { get; set; }
        public int PollingIntervalMs { get; set; }

        // Multi-port monitoring (dynamic - edit MonitoredPorts/PortLabels to taste).
        // Defaults cover the common local LLM servers; PortStatus auto-sizes to match.
        public int[] MonitoredPorts { get; set; }
        public string[] PortLabels { get; set; }
        public ServerStatus[] PortStatus { get; set; }

        // Background image path
        public string BackgroundImagePath { get; set; }

        protected void InitializeDefaults()
        {
            ServerUrl = "http://localhost:8081/health";
            OnlineImagePath = "";
            OfflineImagePath = "";
            PollingIntervalMs = 5000;
            MonitoredPorts = new int[] { 8081, 8000, 1234, 11434, 5000 };
            PortLabels = new string[] { "llama.cpp", "vLLM", "LM Studio", "Ollama", "TextGen" };
            PortStatus = new ServerStatus[MonitoredPorts.Length];
            BackgroundImagePath = "";
        }
    }
}
