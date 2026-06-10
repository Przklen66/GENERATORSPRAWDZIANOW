using Generator_sprawdzianów.Models;
using System.Windows;
using System.Windows.Controls;

namespace Generator_sprawdzianów.Views
{
    public class PdfElementTemplateSelector : DataTemplateSelector
    {
        public DataTemplate TaskContentTemplate { get; set; }
        public DataTemplate TextBlockTemplate { get; set; }
        public DataTemplate ImageBlockTemplate { get; set; }
        public DataTemplate OpenTaskMarkerTemplate { get; set; }
        public DataTemplate QuestionSectionTemplate { get; set; }
        public DataTemplate SeparatorTemplate { get; set; }
        public DataTemplate SubpointsTaskTemplate { get; set; }


        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            switch (item)
            {
                case TaskContentElement:
                    return TaskContentTemplate;

                case TextBlockElement:
                    return TextBlockTemplate;

                case ImageBlockElement:
                    return ImageBlockTemplate;

                case OpenTaskMarkerElement:
                    return OpenTaskMarkerTemplate;

                case QuestionSectionBlockElement:
                    return QuestionSectionTemplate;

                case SeparatorElement:
                    return SeparatorTemplate;
                
                case SubpointsTaskElement:
                    return SubpointsTaskTemplate;


            }


            return base.SelectTemplate(item, container);
        }
    }
}
