using System.Windows.Markup;

// Apps reference the shared views and controls with one XML namespace: xmlns:kit="urn:DesktopKit.App".
[assembly: XmlnsDefinition("urn:DesktopKit.App", "DesktopKit.App.Controls")]
[assembly: XmlnsDefinition("urn:DesktopKit.App", "DesktopKit.App.Settings")]
[assembly: XmlnsPrefix("urn:DesktopKit.App", "kit")]
