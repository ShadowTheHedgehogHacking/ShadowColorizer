using System.IO;
using System.Xml;

namespace ShadowColorizer.Classes;

public class xShadowColorsFile
{
    private XmlDocument xml;
    public string MainColorHexString = "0x311C10";
    public string AccentColorHexString = "0xDE0000";
    public string? JumpAuraColorHexString;
    public string? TrailAuraColorHexString;
    
    public void LoadSettings(string filePath)
    {
        if (xml == null)
        {
            xml = new XmlDocument();
            try
            {
                xml.Load(filePath);
            }
            catch(IOException e)
            {
                SaveSettings(filePath);
            }
        }

        foreach (XmlElement node in xml.DocumentElement)
        {
            if (node.Name == "MainColor")
            {
                MainColorHexString = node.InnerText;
            }
            
            if (node.Name == "AccentColor")
            {
                AccentColorHexString = node.InnerText;
            }

            if (node.Name == "JumpAuraColor")
            {
                JumpAuraColorHexString = node.InnerText;
            }

            if (node.Name == "TrailAuraColor")
            {
                TrailAuraColorHexString = node.InnerText;
            }

            if (node.Name == "AuraColor")
            {
                JumpAuraColorHexString ??= node.InnerText;
                TrailAuraColorHexString ??= node.InnerText;
            }
        }
    }
    
    public void SaveSettings(string savePath)
    {
        xml = new XmlDocument();

        var mainNode = xml.CreateElement("Settings");

        var xmlElementOnboardingComplete = xml.CreateElement("MainColor");
        xmlElementOnboardingComplete.InnerText = MainColorHexString;
        
        var xmlElementDolphinBinLocation = xml.CreateElement("AccentColor");
        xmlElementDolphinBinLocation.InnerText = AccentColorHexString;

        xml.AppendChild(mainNode);
        mainNode.AppendChild(xmlElementOnboardingComplete);
        mainNode.AppendChild(xmlElementDolphinBinLocation);

        if (JumpAuraColorHexString != null)
        {
            var xmlElementJumpAuraColor = xml.CreateElement("JumpAuraColor");
            xmlElementJumpAuraColor.InnerText = JumpAuraColorHexString;
            mainNode.AppendChild(xmlElementJumpAuraColor);
        }

        if (TrailAuraColorHexString != null)
        {
            var xmlElementTrailAuraColor = xml.CreateElement("TrailAuraColor");
            xmlElementTrailAuraColor.InnerText = TrailAuraColorHexString;
            mainNode.AppendChild(xmlElementTrailAuraColor);
        }
        
        xml.Save(savePath);
    }
}