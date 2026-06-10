using Generator_sprawdzianów.Models;
using Generator_sprawdzianów.ViewModels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.ObjectModel;

namespace Generator_sprawdzianów.Services
{
    public static class ProjectUpgradeHelper
    {
        public static ProjectModel UpgradeOldProject(dynamic old)
        {
            var project = new ProjectModel
            {
                Mode = (ExamMode)(int)old.Mode,
                Sections = new List<QuestionSection>()
            };

            // ⭐ Sekcje są w old.Sections["$values"]
            foreach (var oldSection in old.Sections["$values"])
            {
                var section = new QuestionSection
                {
                    Name = (string?)oldSection["Name"] ?? "Sekcja",
                    AllowShuffle = (bool?)oldSection["AllowShuffle"] ?? false,
                    ShuffleAnswers = (bool?)oldSection["ShuffleAnswers"] ?? false,
                    Questions = new ObservableCollection<TestQuestionModel>()
                };

                foreach (var oldQ in oldSection["Questions"]["$values"])
                {
                    var q = new TestQuestionModel
                    {
                        Text = (string?)oldQ["Text"] ?? "",
                        ImagePath = (string?)oldQ["ImagePath"],
                        Type = (QuestionType)((int?)oldQ["Type"] ?? 0),
                        Points = (int?)oldQ["Points"] ?? 1,
                        AnswersToDraw = (int?)oldQ["AnswersToDraw"] ?? 4,
                        Answers = new ObservableCollection<AnswerOption>(),
                        MatchingLeft = new ObservableCollection<MatchingLeftItem>(),
                        MatchingRight = new ObservableCollection<MatchingRightItem>()
                    };

                    foreach (var oldA in oldQ["Answers"]["$values"])
                    {
                        var a = new AnswerOption
                        {
                            Text = (string?)oldA["Text"] ?? "",
                            IsCorrect = (bool?)oldA["IsCorrect"] ?? false,
                            ImagePath = (string?)oldA["ImagePath"],
                            ParentQuestion = q
                        };

                        q.Answers.Add(a);
                    }

                    foreach (var oldL in oldQ["MatchingLeft"]["$values"])
                    {
                        q.MatchingLeft.Add(new MatchingLeftItem
                        {
                            Text = (string?)oldL["Text"] ?? "",
                            CorrectRightIndex = (int?)oldL["CorrectRightIndex"] ?? 0
                        });
                    }

                    foreach (var oldR in oldQ["MatchingRight"]["$values"])
                    {
                        q.MatchingRight.Add(new MatchingRightItem
                        {
                            Text = (string?)oldR["Text"] ?? ""
                        });
                    }

                    section.Questions.Add(q);
                }

                project.Sections.Add(section);
            }


            // ⭐⭐⭐ TUTAJ WKLEJ MIGRACJĘ PDF SETTINGS ⭐⭐⭐

            var oldPdf = old.PdfSettings;

            project.PdfSettings = new PdfSettings
            {
                FontSize = (int?)oldPdf["FontSize"] ?? 11,
                FontFamily = (string?)oldPdf["FontFamily"] ?? "Inter",
                VariantFontSize = (int?)oldPdf["VariantFontSize"] ?? 18,
                Variants = oldPdf["Variants"]?["$values"]?.ToObject<List<string>>() ?? new List<string>(),
                Header = oldPdf["Header"]?.ToObject<PdfHeader>() ?? new PdfHeader(),
                Footer = oldPdf["Footer"]?.ToObject<PdfFooter>() ?? new PdfFooter(),
                Elements = new ObservableCollection<PdfElement>()
            };

            // ⭐ ELEMENTY PDF
            var oldElements = oldPdf["Elements"]?["$values"];
            if (oldElements != null)
            {
                foreach (var el in oldElements)
                {
                    var element = JsonConvert.DeserializeObject<PdfElement>(
                        el.ToString(),
                        new JsonSerializerSettings
                            {
                            TypeNameHandling = TypeNameHandling.All,
                            SerializationBinder = new LegacyAssemblyBinder()
                            });




                    if (element != null)
                    {
                        // ⭐ NAPRAWA KLUCZOWA — stare projekty nie mają pola Type
                        if (element is ImageBlockElement)
                            element.Type = PdfElementType.ImageBlock;

                        project.PdfSettings.Elements.Add(element);
                    }

                }
            }



            // ⭐⭐⭐ KONIEC MIGRACJI PDF SETTINGS ⭐⭐⭐

            return project;

        }
    }
}
