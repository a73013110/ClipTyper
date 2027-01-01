using Avalonia.Metadata;

// Apps reference the design system with one XML namespace: xmlns:ui="urn:DesktopKit.UI".
[assembly: XmlnsDefinition("urn:DesktopKit.UI", "DesktopKit.UI.Accessibility")]
[assembly: XmlnsDefinition("urn:DesktopKit.UI", "DesktopKit.UI.Controls")]
[assembly: XmlnsDefinition("urn:DesktopKit.UI", "DesktopKit.UI.Motion")]
[assembly: XmlnsDefinition("urn:DesktopKit.UI", "DesktopKit.UI.Theming")]
[assembly: XmlnsDefinition("urn:DesktopKit.UI", "DesktopKit.UI.Themes")]
[assembly: XmlnsPrefix("urn:DesktopKit.UI", "ui")]
