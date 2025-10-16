using ImageMagick;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ShippingLabelPrinter2
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

		private void Button_Click(object sender, RoutedEventArgs e)
		{
			ImageMagick.MagickNET.SetGhostscriptDirectory(@"C:\Program Files\gs\gs10.05.1\bin");

			// Settings the density to 300 dpi will create an image with a better quality
			var settings = new MagickReadSettings { Density = new Density(300) };

			using var image = new MagickImage();

			image.Read(@"C:\Users\max.holder\Downloads\DHL-Paketmarke_PAKDWRNAKNPM_Chassis_Factory.pdf", settings);
			//image.Read(@"C:\Users\max.holder\Downloads\Retourenlabel.PDF", settings);

			image.Rotate(90);
			image.Crop(image.Width / 2 - 50, image.Height, Gravity.East);
			image.Trim();

			const float deviationThreshold = 0.05f;
			const int spaceToLeave = 40;
			const int resizePercentage = 10;
			const int whiteSpaceThreshold = 100;

			var spansOfWhiteSpace = IdentifyWhiteSpaceRowAreas(image, deviationThreshold, resizePercentage);

			foreach (var span in spansOfWhiteSpace)
			{
				if (span.Length * resizePercentage < whiteSpaceThreshold)
				{
					continue;
				}

				image.ChopVertical(
					(span.Start * resizePercentage) + (spaceToLeave / 2),
					(span.Length * resizePercentage) - spaceToLeave);
			}

			image.Write("mjpgoutput.png");
		}

		private static Stack<Span> IdentifyWhiteSpaceRowAreas(MagickImage image, float deviationThreshold, int resizePercentage)
		{
			using var infoImage = new MagickImage(image);
			infoImage.Resize(new Percentage(resizePercentage));
			infoImage.ResetPage();
			var stdDeviationInInfoImage = infoImage.CropToTiles(new MagickGeometry("x1")).Select(x =>
			{
				x.ResetPage();
				return float.Parse(x.FormatExpression("%[fx:standard_deviation]")!);
			});

			float prev = float.NaN;
			var spansOfWhiteSpace = new Stack<Span>();
			int i = 0;

			foreach (var tile in stdDeviationInInfoImage)
			{
				if (tile < deviationThreshold)
				{
					if (prev != tile)
					{
						spansOfWhiteSpace.Push(new Span(i));
					}
					else
					{
						spansOfWhiteSpace.Peek().Length++;
					}
				}

				prev = tile;
				i++;
			}

			return spansOfWhiteSpace;
		}
	}

	public class Span(int start, uint length = 1)
	{
		public int Start { get; } = start;
		public uint Length { get; set; } = length;
	}
}