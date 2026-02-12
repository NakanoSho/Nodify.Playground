using System;
using System.Globalization;
using System.Windows.Data;

namespace Nodify.Playground
{
    /// <summary>
    /// Maps endpoint connector side to a StepConnection position.
    /// </summary>
    public class FlowToConnectorPositionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ConnectionViewModel connection)
            {
                var connector = parameter is "Input" ? connection.Input : connection.Output;
                return ToPosition(connector.Side);
            }

            return value;
        }

        private static ConnectorPosition ToPosition(ConnectorSide side)
            => side switch
            {
                ConnectorSide.Top => ConnectorPosition.Top,
                ConnectorSide.Bottom => ConnectorPosition.Bottom,
                ConnectorSide.Left => ConnectorPosition.Left,
                ConnectorSide.Right => ConnectorPosition.Right,
                _ => ConnectorPosition.Right
            };

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
