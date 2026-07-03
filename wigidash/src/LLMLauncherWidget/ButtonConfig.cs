using System;
using System.Collections.Generic;
using System.IO;

namespace LLMLauncherWidget
{
    public class IconConfig
    {
        public string Active { get; set; }
        public string Inactive { get; set; }

        public IconConfig()
        {
            Active = "";
            Inactive = "";
        }
    }

    public class ButtonConfig
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string ScriptPath { get; set; }
        public int Port { get; set; }
        public string ExpectedModel { get; set; }
        public string ServerType { get; set; }
        public IconConfig Icons { get; set; }
        public string AlternateScriptPath { get; set; } // For orchestrator CPU mode
        public string AlternateDisplaySuffix { get; set; } // Display suffix for alternate mode (e.g., "CPU")
        public string StopScriptPath { get; set; } // For toggle behavior (stop when running)
        public int RadioGroup { get; set; } // Radio group ID (0 = none, 1+ = mutually exclusive group)
        public string PollHost { get; set; } // Remote host for health checks (default: 127.0.0.1)

        public ButtonConfig()
        {
            Id = "";
            DisplayName = "";
            ScriptPath = "";
            Port = 8081;
            ExpectedModel = "";
            ServerType = "LlamaCpp";
            Icons = new IconConfig();
            AlternateScriptPath = "";
            AlternateDisplaySuffix = "";
            StopScriptPath = "";
            RadioGroup = 0;
            PollHost = "127.0.0.1";
        }
    }

    public class LayoutConfig
    {
        public string Type { get; set; }
        public int MaxColumns { get; set; }
        public int ButtonSpacing { get; set; }
        public int ButtonPadding { get; set; }

        public LayoutConfig()
        {
            Type = "dynamic";
            MaxColumns = 3;
            ButtonSpacing = 10;
            ButtonPadding = 5;
        }
    }

    public class WidgetConfig
    {
        public int Version { get; set; }
        public LayoutConfig Layout { get; set; }
        public List<ButtonConfig> Buttons { get; set; }

        // Optional top-level router config. Defaults match a stock llama.cpp router
        // on localhost:8081, so existing buttons.json files keep working unchanged.
        public string RouterHost { get; set; }
        public int RouterPort { get; set; }
        // Local ports the KILL button scans to decide if any LLM server is still alive.
        public int[] ServerPorts { get; set; }

        public WidgetConfig()
        {
            Version = 1;
            Layout = new LayoutConfig();
            Buttons = new List<ButtonConfig>();
            RouterHost = "127.0.0.1";
            RouterPort = 8081;
            ServerPorts = new int[] { 8081, 8083, 8085 };
        }

        public static WidgetConfig LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
                return null;

            string json = File.ReadAllText(filePath);
            try
            {
                return ParseJson(json);
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private static WidgetConfig ParseJson(string json)
        {
            Dictionary<string, object> root = JsonConfig.Parse(json) as Dictionary<string, object>;
            if (root == null)
                throw new FormatException("Root JSON value must be an object");

            WidgetConfig config = new WidgetConfig();

            config.Version = GetInt(root, "version", config.Version);

            object layoutObj;
            if (root.TryGetValue("layout", out layoutObj))
            {
                Dictionary<string, object> layoutDict = layoutObj as Dictionary<string, object>;
                if (layoutDict != null)
                    config.Layout = ParseLayout(layoutDict);
            }

            // Parse optional top-level router config: "router": { "host": "...", "port": 8081 }
            object routerObj;
            if (root.TryGetValue("router", out routerObj))
            {
                Dictionary<string, object> routerDict = routerObj as Dictionary<string, object>;
                if (routerDict != null)
                {
                    config.RouterHost = GetString(routerDict, "host", config.RouterHost);
                    config.RouterPort = GetInt(routerDict, "port", config.RouterPort);
                }
            }

            // Parse optional "serverPorts": [8081, 8083, 8085]
            object serverPortsObj;
            if (root.TryGetValue("serverPorts", out serverPortsObj))
            {
                List<object> portsList = serverPortsObj as List<object>;
                if (portsList != null && portsList.Count > 0)
                {
                    List<int> ports = new List<int>();
                    for (int i = 0; i < portsList.Count; i++)
                    {
                        if (portsList[i] is double)
                            ports.Add((int)(double)portsList[i]);
                    }
                    if (ports.Count > 0)
                        config.ServerPorts = ports.ToArray();
                }
            }

            // Parse buttons array
            object buttonsObj;
            if (root.TryGetValue("buttons", out buttonsObj))
            {
                List<object> buttonsList = buttonsObj as List<object>;
                if (buttonsList != null)
                    config.Buttons = ParseButtons(buttonsList);
            }

            return config;
        }

        private static LayoutConfig ParseLayout(Dictionary<string, object> obj)
        {
            LayoutConfig layout = new LayoutConfig();
            layout.Type = GetString(obj, "type", layout.Type);
            layout.MaxColumns = GetInt(obj, "maxColumns", layout.MaxColumns);
            layout.ButtonSpacing = GetInt(obj, "buttonSpacing", layout.ButtonSpacing);
            layout.ButtonPadding = GetInt(obj, "buttonPadding", layout.ButtonPadding);
            return layout;
        }

        private static string GetString(Dictionary<string, object> obj, string key, string defaultValue)
        {
            object value;
            if (obj.TryGetValue(key, out value) && value is string)
                return (string)value;
            return defaultValue;
        }

        private static int GetInt(Dictionary<string, object> obj, string key, int defaultValue)
        {
            object value;
            if (obj.TryGetValue(key, out value) && value is double)
                return (int)(double)value;
            return defaultValue;
        }

        private static List<ButtonConfig> ParseButtons(List<object> list)
        {
            List<ButtonConfig> buttons = new List<ButtonConfig>();

            for (int i = 0; i < list.Count; i++)
            {
                Dictionary<string, object> buttonDict = list[i] as Dictionary<string, object>;
                if (buttonDict == null)
                    continue;

                ButtonConfig btn = new ButtonConfig();

                btn.Id = GetString(buttonDict, "id", btn.Id);
                btn.DisplayName = GetString(buttonDict, "displayName", btn.DisplayName);
                btn.ScriptPath = GetString(buttonDict, "scriptPath", btn.ScriptPath);
                btn.Port = GetInt(buttonDict, "port", btn.Port);
                btn.ExpectedModel = GetString(buttonDict, "expectedModel", btn.ExpectedModel);
                btn.ServerType = GetString(buttonDict, "serverType", btn.ServerType);
                btn.AlternateScriptPath = GetString(buttonDict, "alternateScriptPath", btn.AlternateScriptPath);
                btn.AlternateDisplaySuffix = GetString(buttonDict, "alternateDisplaySuffix", btn.AlternateDisplaySuffix);
                btn.StopScriptPath = GetString(buttonDict, "stopScriptPath", btn.StopScriptPath);
                btn.RadioGroup = GetInt(buttonDict, "radioGroup", btn.RadioGroup);
                btn.PollHost = GetString(buttonDict, "pollHost", btn.PollHost);

                object iconsObj;
                if (buttonDict.TryGetValue("icons", out iconsObj))
                {
                    Dictionary<string, object> iconsDict = iconsObj as Dictionary<string, object>;
                    if (iconsDict != null)
                    {
                        btn.Icons.Active = GetString(iconsDict, "active", btn.Icons.Active);
                        btn.Icons.Inactive = GetString(iconsDict, "inactive", btn.Icons.Inactive);
                    }
                }

                if (!string.IsNullOrEmpty(btn.Id))
                    buttons.Add(btn);
            }

            return buttons;
        }

        // Save config to file
        public void SaveToFile(string filePath)
        {
            using (StreamWriter writer = new StreamWriter(filePath))
            {
                writer.WriteLine("{");
                writer.WriteLine("  \"version\": " + Version + ",");
                writer.WriteLine("  \"layout\": {");
                writer.WriteLine("    \"type\": \"" + JsonConfig.EscapeString(Layout.Type) + "\",");
                writer.WriteLine("    \"maxColumns\": " + Layout.MaxColumns + ",");
                writer.WriteLine("    \"buttonSpacing\": " + Layout.ButtonSpacing + ",");
                writer.WriteLine("    \"buttonPadding\": " + Layout.ButtonPadding);
                writer.WriteLine("  },");
                writer.WriteLine("  \"router\": {");
                writer.WriteLine("    \"host\": \"" + JsonConfig.EscapeString(RouterHost) + "\",");
                writer.WriteLine("    \"port\": " + RouterPort);
                writer.WriteLine("  },");
                string[] portStrings = new string[ServerPorts.Length];
                for (int p = 0; p < ServerPorts.Length; p++)
                    portStrings[p] = ServerPorts[p].ToString();
                writer.WriteLine("  \"serverPorts\": [" + string.Join(", ", portStrings) + "],");
                writer.WriteLine("  \"buttons\": [");

                for (int i = 0; i < Buttons.Count; i++)
                {
                    var btn = Buttons[i];
                    writer.WriteLine("    {");
                    writer.WriteLine("      \"id\": \"" + JsonConfig.EscapeString(btn.Id) + "\",");
                    writer.WriteLine("      \"displayName\": \"" + JsonConfig.EscapeString(btn.DisplayName) + "\",");
                    writer.WriteLine("      \"scriptPath\": \"" + JsonConfig.EscapeString(btn.ScriptPath) + "\",");
                    writer.WriteLine("      \"port\": " + btn.Port + ",");
                    writer.WriteLine("      \"expectedModel\": \"" + JsonConfig.EscapeString(btn.ExpectedModel) + "\",");
                    writer.WriteLine("      \"serverType\": \"" + JsonConfig.EscapeString(btn.ServerType) + "\",");
                    if (btn.RadioGroup > 0)
                    {
                        writer.WriteLine("      \"radioGroup\": " + btn.RadioGroup + ",");
                    }
                    if (!string.IsNullOrEmpty(btn.PollHost) && btn.PollHost != "127.0.0.1")
                    {
                        writer.WriteLine("      \"pollHost\": \"" + JsonConfig.EscapeString(btn.PollHost) + "\",");
                    }
                    if (!string.IsNullOrEmpty(btn.AlternateScriptPath))
                    {
                        writer.WriteLine("      \"alternateScriptPath\": \"" + JsonConfig.EscapeString(btn.AlternateScriptPath) + "\",");
                        writer.WriteLine("      \"alternateDisplaySuffix\": \"" + JsonConfig.EscapeString(btn.AlternateDisplaySuffix) + "\",");
                    }
                    if (!string.IsNullOrEmpty(btn.StopScriptPath))
                    {
                        writer.WriteLine("      \"stopScriptPath\": \"" + JsonConfig.EscapeString(btn.StopScriptPath) + "\",");
                    }
                    writer.WriteLine("      \"icons\": {");
                    writer.WriteLine("        \"active\": \"" + JsonConfig.EscapeString(btn.Icons.Active) + "\",");
                    writer.WriteLine("        \"inactive\": \"" + JsonConfig.EscapeString(btn.Icons.Inactive) + "\"");
                    writer.WriteLine("      }");
                    writer.Write("    }");
                    if (i < Buttons.Count - 1)
                        writer.WriteLine(",");
                    else
                        writer.WriteLine();
                }

                writer.WriteLine("  ]");
                writer.WriteLine("}");
            }
        }

        // Create default config — minimal example matching wigi-llm's buttons-starter.json schema.
        // Users should drop their own buttons.json into the widget directory; this fallback
        // exists so the widget doesn't render empty on first load.
        public static WidgetConfig CreateDefault()
        {
            WidgetConfig config = new WidgetConfig();
            config.Version = 2;
            config.Layout = new LayoutConfig { Type = "dynamic", MaxColumns = 2, ButtonSpacing = 8, ButtonPadding = 4 };

            config.Buttons.Add(new ButtonConfig
            {
                Id = "kill",
                DisplayName = "KILL ALL",
                ScriptPath = "wsl --exec /home/YOUR_USER/wigi-llm/scripts/kill-all-llm.sh",
                Port = -1,
                ExpectedModel = "",
                ServerType = "Kill",
                Icons = new IconConfig { Active = "icon_kill_active.png", Inactive = "icon_kill_off.png" }
            });

            config.Buttons.Add(new ButtonConfig
            {
                Id = "router",
                DisplayName = "Router ON",
                ScriptPath = "wsl --exec /home/YOUR_USER/wigi-llm/scripts/start-router.sh start",
                Port = 8081,
                ExpectedModel = "",
                ServerType = "LlamaCpp",
                Icons = new IconConfig { Active = "icon_router_active.png", Inactive = "icon_router_off.png" }
            });

            return config;
        }
    }
}
