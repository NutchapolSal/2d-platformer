using Microsoft.Xna.Framework;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Myra.Graphics2D.UI.Properties;

namespace Platformer;
public static class DebugMenu
{

    public static PropertyGrid CreateDebugMenu()
    {
        PropertyGrid propertyGrid = new PropertyGrid
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidBrush(new Color(0, 0, 0, 0.5f)),
            Object = new DebugOptionsProxy(),
            Visible = false
        };

        return propertyGrid;
    }
}