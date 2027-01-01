using Avalonia.Metadata;

// Apps reference the shared views and controls with one XML namespace: xmlns:kit="urn:DesktopKit.App".
[assembly: XmlnsDefinition("urn:DesktopKit.App", "DesktopKit.App")]
[assembly: XmlnsDefinition("urn:DesktopKit.App", "DesktopKit.App.Controls")]
[assembly: XmlnsDefinition("urn:DesktopKit.App", "DesktopKit.App.Settings")]
[assembly: XmlnsDefinition("urn:DesktopKit.App", "DesktopKit.App.Themes")]
[assembly: XmlnsDefinition("urn:DesktopKit.App", "DesktopKit.App.Views")]
[assembly: XmlnsPrefix("urn:DesktopKit.App", "kit")]
