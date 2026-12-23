using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Booking.Models;
using Booking.Services;
using medico_backend.Model;
using MedicoAi.Services;

namespace Booking.Components.Pages.Consultation
{
    public class ParsedConsultationSpeech
    {
        public string ClinicalNotes { get; set; } = string.Empty;
        public List<string> Symptoms { get; set; } = new();
        public string ClinicalExamination { get; set; } = string.Empty;
        public string Diagnosis { get; set; } = string.Empty;
        public string Advice { get; set; } = string.Empty;
        public string FollowUpNotes { get; set; } = string.Empty;
        public List<string> BodyRegions { get; set; } = new();
        public List<OpPrescriptionDetailModel> Prescriptions { get; set; } = new();
        public List<OpInvestigationDetailModel> Investigations { get; set; } = new();
        public List<string> RemovedMedicines { get; set; } = new();
        public bool SaveAsTemplate { get; set; }
        public string TemplateName { get; set; } = string.Empty;

        // Vitals
        public bool VitalsNormal { get; set; }
        public int? BpSystolic { get; set; }
        public int? BpDiastolic { get; set; }
        public decimal? TemperatureF { get; set; }
        public decimal? WeightKg { get; set; }
        public decimal? Spo2 { get; set; }
        public int? PulseRate { get; set; }
        public int? RespiratoryRate { get; set; }
        public string PastIllness { get; set; } = string.Empty;
        public string Allergies { get; set; } = string.Empty;
        public int? FollowUpDays { get; set; }
        public int? PatientAgeYears { get; set; }
        public string? PatientGender { get; set; }
    }

    public static class ConsultationSpeechParser
    {
        private static readonly string[] KnownSymptoms =
        {
            "Fever", "Cold", "Cough", "Headache", "Body Pain", "Sore Throat",
            "Vomiting", "Nausea", "Diarrhea", "Dizziness", "Chest Pain", "Fatigue"
        };

        private static readonly string[] KnownDiagnoses =
        {
            "Dengue Fever", "Viral Fever", "Typhoid Fever", "Malaria", "Acute Bronchitis",
            "Upper Respiratory Tract Infection", "URTI", "Gastritis", "Hypertension",
            "Diabetes Mellitus", "Migraine", "Urinary Tract Infection", "Sinusitis", "Tonsillitis"
        };

        private static readonly string[] CommonDrugs =
        {
            "Paracetamol", "Dolo", "Crocin", "Azithromycin", "Amoxicillin", "Augmentin",
            "Pantoprazole", "Omeprazole", "Cetirizine", "Levocetirizine", "Ibuprofen",
            "Aceclofenac", "Metformin", "Atorvastatin", "Montelukast", "Ambroxol", "Rabeprazole"
        };

        private static readonly HashSet<string> NonDrugWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "PATIENT", "NORMAL", "WATER", "FLUID", "FLUIDS", "COOL", "HOSPITAL", "MEDICINE",
            "MEDICINES", "TABLET", "CAPSULE", "SYRUP", "SOLUTION", "DROPS", "CREAM", "GEL",
            "KIT", "CARE", "PLUS", "TEST", "DAYS", "DAILY", "FEVER", "COLD", "COUGH",
            "BLOOD", "CHECK", "TAKING", "START", "FOLLOW", "REVIEW", "VISIT", "RECORDING",
            "DOCTOR", "CLINIC", "HEALTH", "FIRST", "SECOND", "THIRD", "SMALL", "LARGE", "PLAIN"
        };

        private const string ClosingCommandPattern =
            @"(?:\b(?:that'?s\s+all(?:\s+(?:please|and))?\s+save(?:\s+it)?|done\s+(?:and|please)?\s*save(?:\s+it)?|(?:please\s+)?save\s+(?:it|the\s+details|all)|that'?s\s+all|that\s+is\s+all|stop\s+recording|close\s+recording|finish\s+recording|done\s+recording|please\s+update\s+(?:the\s+)?(?:above\s+)?(?:status|fields|details)|update\s+(?:the\s+)?(?:above\s+)?(?:status|fields|details)|(?:(?:i'?m|we'?re|we\s+are|all|ok|okay)\s+)?done)\b[.!,\s]*)$";

        private const string SaveClosingPattern =
            @"(?:\b(?:that'?s\s+all(?:\s+(?:please|and))?\s+save(?:\s+it)?|done\s+(?:and|please)?\s*save(?:\s+it)?|(?:please\s+)?save\s+(?:it|the\s+details|all))\b[.!,\s]*)$";

        public static bool HasSaveClosingCommand(string transcript)
        {
            if (string.IsNullOrWhiteSpace(transcript)) return false;
            return Regex.IsMatch(transcript, SaveClosingPattern, RegexOptions.IgnoreCase);
        }

        public static string StripClosingCommand(string transcript)
        {
            if (string.IsNullOrWhiteSpace(transcript)) return string.Empty;
            return Regex.Replace(
                transcript,
                ClosingCommandPattern,
                "",
                RegexOptions.IgnoreCase).Trim();
        }

        public static string DetectConfirmationIntent(string transcript)
        {
            if (string.IsNullOrWhiteSpace(transcript)) return "NONE";
            var t = transcript.ToLowerInvariant().Trim();
            if (Regex.IsMatch(t, @"\b(finalize|finalise|complete case)\b")) return "FINALIZE";
            if (Regex.IsMatch(t, @"\b(cancel|never mind|stop|exit|close|no thanks)\b") && !t.Contains("add") && !t.Contains("remove")) return "CANCEL";
            if (Regex.IsMatch(t, @"\b(yes|yeah|proceed|go ahead|save|confirm|ok|okay|do it)\b") &&
                !t.Contains("add ") && !t.Contains("remove ") && !t.Contains("change "))
                return "PROCEED";
            return "EDIT";
        }

        public static bool HasClosingCommand(string transcript)
        {
            if (string.IsNullOrWhiteSpace(transcript)) return false;
            return Regex.IsMatch(
                transcript,
                ClosingCommandPattern,
                RegexOptions.IgnoreCase);
        }

        public static async Task<ParsedConsultationSpeech> ParseSmartAsync(
            string transcript,
            List<item_master>? pharmacyItems = null,
            OllamaAiService? aiService = null,
            OpenRouterAiService? openRouterService = null,
            string? audioBase64 = null)
        {
            var cleaned = StripClosingCommand(transcript);
            if (string.IsNullOrWhiteSpace(cleaned) && string.IsNullOrWhiteSpace(audioBase64))
                return new ParsedConsultationSpeech();

            var regexFallback = Parse(cleaned, pharmacyItems);

            if (openRouterService != null && openRouterService.IsConfigured)
            {
                try
                {
                    var orPrompt = BuildMedicalPrompt(cleaned, !string.IsNullOrWhiteSpace(audioBase64));
                    var orRaw = await openRouterService.GenerateMedicalJsonAsync(orPrompt, audioBase64, "webm");
                    var orParsed = ParseAiJson(orRaw);
                    if (orParsed != null)
                    {
                        MergeMissingFields(orParsed, regexFallback);
                        EnrichWithPharmacyCodes(orParsed, pharmacyItems);
                        DetectBodyRegions(string.IsNullOrWhiteSpace(cleaned) ? orParsed.ClinicalNotes : cleaned, orParsed);
                        return orParsed;
                    }
                }
                catch { }
            }

            if (aiService != null && !string.IsNullOrWhiteSpace(cleaned))
            {
                try
                {
                    var aiParsed = await TryParseWithAiAsync(cleaned, aiService);
                    if (aiParsed != null)
                    {
                        MergeMissingFields(aiParsed, regexFallback);
                        EnrichWithPharmacyCodes(aiParsed, pharmacyItems);
                        DetectBodyRegions(cleaned, aiParsed);
                        return aiParsed;
                    }
                }
                catch { }
            }

            EnrichWithPharmacyCodes(regexFallback, pharmacyItems);
            DetectBodyRegions(cleaned, regexFallback);
            return regexFallback;
        }

        public static void MergeMissingFields(ParsedConsultationSpeech target, ParsedConsultationSpeech fallback)
        {
            if (string.IsNullOrWhiteSpace(target.ClinicalNotes)) target.ClinicalNotes = fallback.ClinicalNotes;
            if (string.IsNullOrWhiteSpace(target.ClinicalExamination)) target.ClinicalExamination = fallback.ClinicalExamination;
            if (string.IsNullOrWhiteSpace(target.Diagnosis)) target.Diagnosis = fallback.Diagnosis;
            if (string.IsNullOrWhiteSpace(target.Advice)) target.Advice = fallback.Advice;
            if (string.IsNullOrWhiteSpace(target.FollowUpNotes)) target.FollowUpNotes = fallback.FollowUpNotes;
            if (!target.VitalsNormal) target.VitalsNormal = fallback.VitalsNormal;
            target.BpSystolic ??= fallback.BpSystolic;
            target.BpDiastolic ??= fallback.BpDiastolic;
            target.TemperatureF ??= fallback.TemperatureF;
            target.WeightKg ??= fallback.WeightKg;
            target.Spo2 ??= fallback.Spo2;
            target.PulseRate ??= fallback.PulseRate;
            target.RespiratoryRate ??= fallback.RespiratoryRate;
            if (string.IsNullOrWhiteSpace(target.PastIllness)) target.PastIllness = fallback.PastIllness;
            if (string.IsNullOrWhiteSpace(target.Allergies)) target.Allergies = fallback.Allergies;
            target.FollowUpDays ??= fallback.FollowUpDays;
            target.PatientAgeYears ??= fallback.PatientAgeYears;
            if (string.IsNullOrWhiteSpace(target.PatientGender)) target.PatientGender = fallback.PatientGender;

            foreach (var rx in fallback.Prescriptions)
            {
                if (!target.Prescriptions.Any(p => p.drug_name.Equals(rx.drug_name, StringComparison.OrdinalIgnoreCase)))
                    target.Prescriptions.Add(rx);
            }
            foreach (var inv in fallback.Investigations)
            {
                if (!target.Investigations.Any(x => x.test_name.Equals(inv.test_name, StringComparison.OrdinalIgnoreCase)))
                    target.Investigations.Add(inv);
            }
        }

        public static string BuildMedicalPrompt(string transcript, bool hasAudio)
        {
            var audioNote = hasAudio
                ? "Listen carefully to the attached two-speaker (Patient + Doctor) consultation audio (it is the primary source of truth) and use the rough browser transcript below only as a secondary hint."
                : "Convert the two-speaker (Patient + Doctor) consultation transcript into strict JSON only.";

            return $@"You are an expert bilingual medical scribe for an Indian clinic. {audioNote}
AUTOMATIC LANGUAGE SUPPORT:
- Both the patient and doctor may speak in Tamil, English, or mixed Tamil+English (Tanglish) in the same conversation. Automatically understand all three without needing any language switch.
- FILTER OUT casual conversation, greetings, and non-medical chatter (e.g., 'vanakkam', 'epdi irukinga', 'ok sir', 'wait pannunga', 'hello', 'thank you'). Capture ONLY clinically relevant facts using medical keywords.
- Separate Patient-reported symptoms/history (for clinicalNotes, translated into clear clinical English) from Doctor-stated Vitals, Diagnosis, Medicines, Investigations, and Treatment Plan.
- STRICT PRESCRIPTION RULE: Put ONLY medicines explicitly prescribed by the doctor for this visit into `prescriptions`. If the patient mentions medicines they ALREADY took at home (e.g. 'I took Dolo / Vicks Action 500'), mention them ONLY in `clinicalNotes` and DO NOT put them in `prescriptions`.
- STRICT INVESTIGATION RULE: Use short canonical test names only ('CBC', 'CRP', 'Malaria', 'Dengue', 'Chest X-Ray', 'ECG', 'RBS', 'LFT', 'RFT', 'HbA1c'). Never emit duplicate synonyms like both 'Complete Blood Count' and 'CBC'.
- STRICT DIAGNOSIS RULE: Return 1 concise primary diagnosis string (not a list of speculative alternatives).
- Translate Tamil medical/dosing terms accurately into English:
  * kaichal/kachal -> Fever; irumal/varattu irumal -> Dry cough; sali -> Cold/Phlegm; thondai vali -> Throat pain; thalai vali -> Headache; udambu vali -> Body pain; vayiru vali -> Abdominal pain; vaanthi -> Vomiting; moochu kashtam -> Breathlessness.
  * oru/rendu/moonu/naalu/anju/ezhu naal -> 1/2/3/4/5/7 days; moonu neram -> TID; rendu neram -> BD; kaalai -> OD; night/iravu -> HS; saapadu apparam -> After food; saapadu munnaadi -> Before food; neraya thanni kudinga -> Adequate hydration; 3 naal kazhichu vaanga -> Review after 3 days.
- Fix speech-to-text errors (e.g. 'BPS' -> 'BP', 'SP vote to'/'SP auto'/'SP voter' -> 'SpO2', 'temporable' -> 'temperature', 'CPP'/'CBSE' -> 'CBC', 'fevor' -> 'Fever', 'describing' -> 'prescribing').
- If the doctor says vitals are normal / all normal, set vitalsNormal: true.

Return ONLY valid JSON (no markdown, no explanation) with this exact schema:
{{
  ""clinicalNotes"": ""concise English clinical summary of patient symptoms, duration, and relevant history (no chatter)"",
  ""symptoms"": [""Fever""],
  ""examination"": ""physical exam or vital findings in English"",
  ""diagnosis"": ""primary diagnosis in English"",
  ""advice"": ""treatment plan and patient advice in English"",
  ""followUpNotes"": ""follow-up instructions in English"",
  ""followUpDays"": null,
  ""patientAgeYears"": null,
  ""patientGender"": null,
  ""vitalsNormal"": false,
  ""bpSystolic"": null,
  ""bpDiastolic"": null,
  ""temperatureF"": null,
  ""weightKg"": null,
  ""spo2"": null,
  ""pulseRate"": null,
  ""respiratoryRate"": null,
  ""prescriptions"": [
    {{ ""drugName"": ""Paracetamol"", ""dose"": ""500 mg"", ""frequency"": ""TID"", ""days"": 3, ""instructions"": ""After food"" }}
  ],
  ""investigations"": [
    {{ ""testName"": ""CBC"", ""remarks"": """" }}
  ]
}}
Browser transcript hint: ""{transcript.Replace("\"", "'")}""";
        }

        private static async Task<ParsedConsultationSpeech?> TryParseWithAiAsync(string transcript, OllamaAiService aiService)
        {
            var raw = await aiService.GenerateRawAsync(BuildMedicalPrompt(transcript, false));
            return ParseAiJson(raw);
        }

        public static ParsedConsultationSpeech? ParseAiJson(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var start = raw.IndexOf('{');
            var end = raw.LastIndexOf('}');
            if (start < 0 || end <= start) return null;

            var json = raw.Substring(start, end - start + 1);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var res = new ParsedConsultationSpeech
            {
                ClinicalNotes = GetStr(root, "clinicalNotes"),
                ClinicalExamination = GetStr(root, "examination"),
                Diagnosis = GetStr(root, "diagnosis"),
                Advice = GetStr(root, "advice"),
                FollowUpNotes = GetStr(root, "followUpNotes"),
                FollowUpDays = GetInt(root, "followUpDays"),
                PatientAgeYears = GetInt(root, "patientAgeYears"),
                PatientGender = GetStr(root, "patientGender"),
                VitalsNormal = root.TryGetProperty("vitalsNormal", out var vn) && vn.ValueKind == JsonValueKind.True,
                BpSystolic = GetInt(root, "bpSystolic"),
                BpDiastolic = GetInt(root, "bpDiastolic"),
                TemperatureF = GetDec(root, "temperatureF"),
                WeightKg = GetDec(root, "weightKg"),
                Spo2 = GetDec(root, "spo2"),
                PulseRate = GetInt(root, "pulseRate"),
                RespiratoryRate = GetInt(root, "respiratoryRate")
            };

            if (root.TryGetProperty("symptoms", out var symArr) && symArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var s in symArr.EnumerateArray())
                {
                    var val = s.GetString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(val)) res.Symptoms.Add(val);
                }
            }

            if (root.TryGetProperty("prescriptions", out var rxArr) && rxArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var r in rxArr.EnumerateArray())
                {
                    var drug = GetStr(r, "drugName");
                    if (string.IsNullOrWhiteSpace(drug) || NonDrugWords.Contains(drug)) continue;
                    var freq = GetStr(r, "frequency");
                    if (string.IsNullOrWhiteSpace(freq)) freq = "OD";
                    var days = r.TryGetProperty("days", out var dProp) && dProp.TryGetInt32(out var dVal) && dVal > 0 ? dVal : 3;
                    var instr = GetStr(r, "instructions");
                    if (string.IsNullOrWhiteSpace(instr)) instr = "After food";

                    res.Prescriptions.Add(new OpPrescriptionDetailModel
                    {
                        drug_name = drug,
                        dose_unit = GetStr(r, "dose"),
                        frequency = freq,
                        days = days,
                        duration = $"{days} Days",
                        route = "ORAL",
                        after_food = !instr.Contains("before", StringComparison.OrdinalIgnoreCase),
                        before_food = instr.Contains("before", StringComparison.OrdinalIgnoreCase),
                        notes = instr
                    });
                }
            }

            if (!res.FollowUpDays.HasValue)
            {
                res.FollowUpDays = ExtractFollowUpDays($"{res.Advice} {res.FollowUpNotes}");
            }

            if (root.TryGetProperty("investigations", out var invArr) && invArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var inv in invArr.EnumerateArray())
                {
                    var tName = GetStr(inv, "testName");
                    if (string.IsNullOrWhiteSpace(tName)) continue;
                    var rem = GetStr(inv, "remarks");
                    foreach (var canonical in NormalizeAndSplitTestNames(tName))
                    {
                        if (!res.Investigations.Any(x => x.test_name.Equals(canonical, StringComparison.OrdinalIgnoreCase)))
                        {
                            res.Investigations.Add(new OpInvestigationDetailModel
                            {
                                test_name = canonical,
                                result_notes = rem,
                                result_value = rem,
                                result_status = string.IsNullOrWhiteSpace(rem) ? "PENDING" : "COMPLETED"
                            });
                        }
                    }
                }
            }

            return res;
        }

        private static string NormalizeTanglishAndStt(string transcript)
        {
            var clean = Regex.Replace(transcript.Trim(), @"\s+", " ");
            clean = Regex.Replace(clean, @"\bfevor\b", "fever", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\bviral science\b", "vital signs", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\bdescribing\b", "prescribing", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:CPP|CBSE)\b", "CBC", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\btemporable\b", "temperature", RegexOptions.IgnoreCase);

            // Common Tamil / Tanglish medical terms -> English clinical keywords
            clean = Regex.Replace(clean, @"\b(?:kaichal|kachal|kaaichal|காய்ச்சல்)\b", "fever", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:varattu\s+irumal|வறட்டு\s+இருமல்)\b", "dry cough", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:irumal|இருமல்)\b", "cough", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:sali|சளி)\b", "cold", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:thondai\s+vali|தொண்டை\s+வலி)\b", "throat pain", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:thalai\s+vali|தலை\s+வலி)\b", "headache", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:udambu\s+vali|உடம்பு\s+வலி)\b", "body pain", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:vayiru\s+vali|வயிறு\s+வலி)\b", "abdominal pain", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:vaanthi|வாந்தி)\b", "vomiting", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:moochu\s+(?:vidrathula\s+)?kashtam|மூச்சு\s+திணறல்)\b", "breathing difficulty", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:saapadu\s+apparam|சாப்பாடு\s+அப்புறம்)\b", "after food", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:saapadu\s+munnaadi|சாப்பாடு\s+முன்னாடி)\b", "before food", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:thanni\s+kudinga|தண்ணி\s+குடிங்க)\b", "advise adequate fluids", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:oru|ஒரு)\b", "1", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:rendu|ரெண்டு)\b", "2", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:moonu|மூணு)\b", "3", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:naalu|நாலு)\b", "4", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:anju|அஞ்சு)\b", "5", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:ezhu|ஏழு)\b", "7", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:naal|நாள்)\b", "days", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:iravu|இரவு)\b", "at night", RegexOptions.IgnoreCase);
            clean = Regex.Replace(clean, @"\b(?:kaalai|காலை)\b", "morning", RegexOptions.IgnoreCase);
            return clean;
        }

        private static string FilterMedicalNotes(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var sentences = Regex.Split(text, @"(?<=[.!?])\s+").Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            if (sentences.Count <= 1) return text;

            var medicalKeywordRegex = new Regex(
                @"\b(fever|cough|cold|pain|headache|throat|vomit|loose\s+stools|appetite|sleep|allerg|diabetes|hypertension|surger|bp|blood\s+pressure|temp|temperature|pulse|respiratory|spo2|oxygen|weight|kg|exam|chest|cardio|abdomen|diagnos|prescrib|tab|tablet|mg|cbc|crp|x-ray|ecg|plan|advise|rest|fluids|monitor|follow|review|hospital|days?|year|male|female|patient|denies|normal)\b",
                RegexOptions.IgnoreCase);

            var kept = sentences.Where(s => medicalKeywordRegex.IsMatch(s)).ToList();
            return kept.Count > 0 ? string.Join(" ", kept) : text;
        }

        public static int? ExtractFollowUpDays(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var m = Regex.Match(text, @"\b(?:follow[\s\-]?up|review|next\s+visit)\s*(?:consultation\s*)?(?:after|in|is|:)?\s*(one|two|three|four|five|six|seven|\d+)\s*days?\b", RegexOptions.IgnoreCase);
            if (!m.Success)
                m = Regex.Match(text, @"\b(one|two|three|four|five|six|seven|\d+)\s*days?\s*(?:after|later|kazhichu)\b", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                var d = ParseNumberWord(m.Groups[1].Value);
                return d > 0 ? d : null;
            }
            return null;
        }

        public static List<string> NormalizeAndSplitTestNames(string raw)
        {
            var results = new List<string>();
            if (string.IsNullOrWhiteSpace(raw)) return results;

            var t = raw.Trim();
            if (t.Contains("complete blood count", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(t, @"\bcbc\b", RegexOptions.IgnoreCase))
                results.Add("CBC");
            if (t.Contains("c-reactive", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(t, @"\bcrp\b", RegexOptions.IgnoreCase))
                results.Add("CRP");
            if (t.Contains("malaria", StringComparison.OrdinalIgnoreCase))
                results.Add("Malaria");
            if (t.Contains("dengue", StringComparison.OrdinalIgnoreCase))
                results.Add("Dengue");
            if (t.Contains("x-ray", StringComparison.OrdinalIgnoreCase) || t.Contains("xray", StringComparison.OrdinalIgnoreCase))
                results.Add(t.Contains("chest", StringComparison.OrdinalIgnoreCase) ? "Chest X-Ray" : "X-Ray");
            if (Regex.IsMatch(t, @"\becg\b", RegexOptions.IgnoreCase))
                results.Add("ECG");
            if (Regex.IsMatch(t, @"\brbs\b", RegexOptions.IgnoreCase))
                results.Add("RBS");
            if (Regex.IsMatch(t, @"\blft\b", RegexOptions.IgnoreCase))
                results.Add("LFT");
            if (Regex.IsMatch(t, @"\brft\b", RegexOptions.IgnoreCase))
                results.Add("RFT");
            if (Regex.IsMatch(t, @"\bhba1c\b", RegexOptions.IgnoreCase))
                results.Add("HbA1c");

            if (results.Count == 0) results.Add(t);
            return results;
        }

        private static string GetStr(JsonElement el, string prop) =>
            el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? string.Empty).Trim() : string.Empty;

        private static int? GetInt(JsonElement el, string prop) =>
            el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

        private static decimal? GetDec(JsonElement el, string prop) =>
            el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d) ? d : null;

        public static ParsedConsultationSpeech Parse(string transcript, List<item_master>? pharmacyItems = null)
        {
            var result = new ParsedConsultationSpeech();
            if (string.IsNullOrWhiteSpace(transcript)) return result;

            var clean = NormalizeTanglishAndStt(transcript);

            var hpiMatch = Regex.Match(clean, @"^(.*?)(?=\b(?:my\s+provisional\s+diagnosis|provisional\s+diagnosis|diagnosis\s+is|prescribe\b|investigations?\s*:|order\s+(?:cbc|crp|x-ray)|treatment\s*plan\s*:))", RegexOptions.IgnoreCase);
            var hpiSummary = hpiMatch.Success ? hpiMatch.Groups[1].Value.Trim().TrimEnd('.', ',', ';') : string.Empty;
            var rawNotes = hpiSummary.Length >= 20 ? $"{hpiSummary}." : clean;
            result.ClinicalNotes = FilterMedicalNotes(rawNotes);

            // 1. Symptoms
            foreach (var sym in KnownSymptoms)
            {
                if (clean.Contains(sym, StringComparison.OrdinalIgnoreCase))
                    result.Symptoms.Add(sym);
            }

            // 2. Vitals extraction
            if (Regex.IsMatch(clean, @"\b(vitals?\s*(?:are|is)?\s*normal|all\s+normal|it'?s\s+normal|bp\s+normal)\b", RegexOptions.IgnoreCase))
            {
                result.VitalsNormal = true;
            }

            var bpMatches = Regex.Matches(clean, @"\b(?:bp|bps|blood\s+pressure|pressure)\s*(?:is|of|as|:)?\s*(\d{2,3})\s*(?:/|by|over|to|and|then|-|\s+)\s*(\d{2,3})\b", RegexOptions.IgnoreCase);
            var bpMatch = bpMatches.Count > 0 ? bpMatches[bpMatches.Count - 1] : null;
            if (bpMatch == null || !bpMatch.Success)
            {
                var standaloneBp = Regex.Match(clean, @"\b(1[0-9]{2}|[7-9]\d)\s*(?:/|by|over)\s*([4-9]\d|1[0-2]\d)\s*(?:mm\s*hg|millimetres|millimeters)?\b", RegexOptions.IgnoreCase);
                if (standaloneBp.Success) bpMatch = standaloneBp;
            }
            if (bpMatch != null && bpMatch.Success && int.TryParse(bpMatch.Groups[1].Value, out var sys) && int.TryParse(bpMatch.Groups[2].Value, out var dia))
            {
                result.BpSystolic = sys;
                result.BpDiastolic = dia;
            }

            var tempMatch = Regex.Match(clean, @"\b(?:temp|temperature|temperatures|temporable|temple|fever)\s*(?:is|of|as|:)?\s*(9[5-9](?:\.\d)?|10[0-7](?:\.\d)?)\b", RegexOptions.IgnoreCase);
            if (!tempMatch.Success)
                tempMatch = Regex.Match(clean, @"\b(9[5-9](?:\.\d)?|10[0-7](?:\.\d)?)\s*(?:°\s*f|deg(?:rees?)?(?:\s+fahrenheit)?|fahrenheit)\b", RegexOptions.IgnoreCase);
            if (tempMatch.Success && decimal.TryParse(tempMatch.Groups[1].Value, out var tempVal))
            {
                result.TemperatureF = tempVal;
            }

            var wtMatch = Regex.Match(clean, @"\b(?:weight|wt)\s*(?:is|of|:)?\s*(\d{2,3}(?:\.\d)?)\s*(?:kg|kilos?|kilograms?)?\b", RegexOptions.IgnoreCase);
            if (wtMatch.Success && decimal.TryParse(wtMatch.Groups[1].Value, out var wtVal))
            {
                result.WeightKg = wtVal;
            }

            var spo2Matches = Regex.Matches(clean, @"\b(?:sp\s*o2|spo2|espio\s*2|sp\s*vote\s*(?:to|2)|sp\s*voter|sp\s*auto|sp\s*o\s*(?:to|two)|spo\s*two|oxygen\s+saturation|oxygen|saturation)\s*(?:is|of|as|:)?\s*(\d{2,3})\s*(?:%|percent|percentage)?\b", RegexOptions.IgnoreCase);
            var spo2Match = spo2Matches.Count > 0 ? spo2Matches[spo2Matches.Count - 1] : null;
            if (spo2Match == null || !spo2Match.Success)
            {
                var standaloneSp = Regex.Match(clean, @"\b(8\d|9\d|100)\s*(?:%|percent|percentage)\s*(?:spo2|oxygen|saturation|on\s+room\s+air)\b", RegexOptions.IgnoreCase);
                if (standaloneSp.Success) spo2Match = standaloneSp;
            }
            if (spo2Match != null && spo2Match.Success && decimal.TryParse(spo2Match.Groups[1].Value, out var spVal))
            {
                result.Spo2 = spVal;
            }

            var pulseMatch = Regex.Match(clean, @"\b(?:pulse\s*(?:rate)?)\s*(?:is|of|:)?\s*(\d{2,3})\b", RegexOptions.IgnoreCase);
            if (pulseMatch.Success && int.TryParse(pulseMatch.Groups[1].Value, out var pVal))
            {
                result.PulseRate = pVal;
            }

            var respMatch = Regex.Match(clean, @"\b(?:respiratory\s*(?:rate)?)\s*(?:is|of|:)?\s*(\d{1,2})\b", RegexOptions.IgnoreCase);
            if (respMatch.Success && int.TryParse(respMatch.Groups[1].Value, out var rrVal))
            {
                result.RespiratoryRate = rrVal;
            }

            // 2b. Medical History (Allergies & Past Illness)
            if (Regex.IsMatch(clean, @"\bno\s+known\s+(?:drug\s+)?allerg", RegexOptions.IgnoreCase))
                result.Allergies = "No Known Drug Allergies";
            if (Regex.IsMatch(clean, @"\bno\s+history\s+of\s+diabetes\s+or\s+hypertension\b", RegexOptions.IgnoreCase))
                result.PastIllness = "No DM / HTN";
            else if (Regex.IsMatch(clean, @"\bpast\s+medical\s+history\s+is\s+unremarkable\b", RegexOptions.IgnoreCase))
                result.PastIllness = "Unremarkable";

            // 3. Diagnosis extraction (explicit keyword OR known diagnoses anywhere, handles unpunctuated STT)
            var diagMatch = Regex.Match(clean, @"\b(?:provisional\s+diagnosis|diagnosis|diagnosed\s+with|impression)\s*(?:is|:|\-)?\s*(.+?)(?=\s*(?:\.|,|;|\bprescribe\b|\bdescribing\b|\bmedicines?\b|\bmedications?\b|\border\b|\binvestigations?\b|\badvise\b|\badvice\b|\btreatment\s*plan\b|\bfollow[\s\-]?up\b|$))", RegexOptions.IgnoreCase);
            if (diagMatch.Success)
            {
                var diagRaw = Regex.Replace(diagMatch.Groups[1].Value.Trim(), @"^(?:is|as)\s+", "", RegexOptions.IgnoreCase).Trim();
                if (!string.IsNullOrWhiteSpace(diagRaw))
                    result.Diagnosis = ToTitleCase(diagRaw);
            }
            else
            {
                foreach (var kd in KnownDiagnoses)
                {
                    if (clean.Contains(kd, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Diagnosis = kd;
                        break;
                    }
                }
            }

            // 4. Investigations extraction (explicit or well-known test names)
            var invTests = new[] { "CBC", "CRP", "RBS", "LFT", "RFT", "HbA1c", "ECG", "Chest X-Ray", "X-Ray", "Dengue NS1", "Widal" };
            foreach (var test in invTests)
            {
                if (Regex.IsMatch(clean, $@"\b{Regex.Escape(test)}\b", RegexOptions.IgnoreCase))
                {
                    if (!result.Investigations.Any(x => x.test_name.Equals(test, StringComparison.OrdinalIgnoreCase)))
                    {
                        result.Investigations.Add(new OpInvestigationDetailModel { test_name = test, result_status = "PENDING" });
                    }
                }
            }

            // 5. Treatment Plan / Advice extraction (capture all advice & treatment plan sentences, handles unpunctuated STT)
            var adviceParts = new List<string>();
            foreach (Match m in Regex.Matches(clean, @"\b(?:advise|advice|treatment\s*plan|plan\s+(?:will\s+be|is)|plan\s*:)\s*[:\-]?\s*(.+?)(?=\s*(?:\.|;|\border\b|\binvestigations?\b|\bprescribe\b|\bdiagnosis\b|\bfollow[\s\-]?up\b|$))", RegexOptions.IgnoreCase))
            {
                var seg = m.Groups[1].Value.Trim();
                if (!string.IsNullOrWhiteSpace(seg)) adviceParts.Add(seg);
            }
            if (adviceParts.Any())
            {
                result.Advice = string.Join(". ", adviceParts);
            }
            else
            {
                var fallbackPlan = Regex.Match(clean, @"\b(?:monitor\b|stay\s+in\s+hospital\b|admit\b|rest\b|adequate\s+fluids\b|plenty\s+of\s+(?:water|fluids)\b|warm\s+salt\s+water\b|review\s+after\b)[^.;]*", RegexOptions.IgnoreCase);
                if (fallbackPlan.Success)
                    result.Advice = fallbackPlan.Value.Trim();
            }

            // 5b. Follow-up days ("after 4 days", "4 days after", "review after four days")
            result.FollowUpDays = ExtractFollowUpDays(clean);
            if (result.FollowUpDays.HasValue)
            {
                result.FollowUpNotes = $"Review after {result.FollowUpDays} days";
            }

            // 5c. Patient Age & Gender if stated by doctor/nurse
            var ageMatch = Regex.Match(clean, @"\b(?:(\d{1,3})\s*(?:-|\s)?\s*(?:years?\s*old|yrs?\s*old|yrs?|years?)|(?:age|vayathu)\s*(?:is|of|:)?\s*(\d{1,3}))\b", RegexOptions.IgnoreCase);
            if (ageMatch.Success)
            {
                var ageRaw = !string.IsNullOrEmpty(ageMatch.Groups[1].Value) ? ageMatch.Groups[1].Value : ageMatch.Groups[2].Value;
                if (int.TryParse(ageRaw, out var ageVal) && ageVal > 0 && ageVal <= 120)
                    result.PatientAgeYears = ageVal;
            }
            if (Regex.IsMatch(clean, @"\b(female|woman|girl|lady|pen)\b", RegexOptions.IgnoreCase))
                result.PatientGender = "Female";
            else if (Regex.IsMatch(clean, @"\b(male|man|boy|gent|aan)\b", RegexOptions.IgnoreCase))
                result.PatientGender = "Male";

            // 6. Clinical Examination extraction (capture all exam sentences)
            var examParts = new List<string>();
            foreach (Match m in Regex.Matches(clean, @"\b(?:on\s+examination|general\s+examination|respiratory\s+examination|cardiovascular\s+examination|no\s+signs\s+of\s+respiratory\s+distress)\b[^.;]*", RegexOptions.IgnoreCase))
            {
                var seg = m.Value.Trim();
                if (!string.IsNullOrWhiteSpace(seg)) examParts.Add(seg);
            }
            if (examParts.Any())
            {
                result.ClinicalExamination = string.Join(". ", examParts);
            }

            // 7. Self-Correction & Negation Detection ("no, don't need Azithromycin", "remove Paracetamol", "instead")
            var negationMatches = Regex.Matches(clean, @"\b(?:no|don'?t\s+need|not\s+needed|remove|cancel|stop|scratch)\s+(?:the\s+)?([a-zA-Z0-9\s]{3,30}?)(?=\s*(?:,|and|give|add|instead|\.|$))", RegexOptions.IgnoreCase);
            foreach (Match nm in negationMatches)
            {
                var phrase = nm.Groups[1].Value.Trim();
                foreach (var drug in CommonDrugs.Concat(pharmacyItems?.Select(p => (p.itemname ?? "").Split(' ').FirstOrDefault() ?? "") ?? Array.Empty<string>()))
                {
                    if (!string.IsNullOrWhiteSpace(drug) && drug.Length >= 5 && phrase.Contains(drug, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!result.RemovedMedicines.Contains(drug, StringComparer.OrdinalIgnoreCase))
                            result.RemovedMedicines.Add(drug);
                    }
                }
            }

            // 8. Template Save Intent ("save this medicine for future use", "save as template ...")
            if (Regex.IsMatch(clean, @"\b(save\s+(?:this\s+)?(?:medicine|medicines|prescription|rx)\s+(?:for\s+future|as\s+template)|remember\s+this\s+(?:for\s+future|prescription))\b", RegexOptions.IgnoreCase))
            {
                result.SaveAsTemplate = true;
                var tmplMatch = Regex.Match(clean, @"\bas\s+(?:a\s+)?template\s+(?:called\s+|named\s+)?([a-zA-Z0-9\s]{3,35})", RegexOptions.IgnoreCase);
                if (tmplMatch.Success) result.TemplateName = ToTitleCase(tmplMatch.Groups[1].Value.Trim());
            }

            // 9. Prescriptions (strict drug matching — ignore generic English words & negated drugs!)
            var drugCandidates = new List<string>(CommonDrugs);
            if (pharmacyItems != null)
            {
                foreach (var item in pharmacyItems)
                {
                    var firstWord = (item.itemname ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(firstWord) &&
                        firstWord.Length >= 6 &&
                        !NonDrugWords.Contains(firstWord) &&
                        !drugCandidates.Contains(firstWord, StringComparer.OrdinalIgnoreCase))
                    {
                        drugCandidates.Add(firstWord);
                    }
                }
            }

            foreach (var drug in drugCandidates)
            {
                if (result.RemovedMedicines.Any(r => r.Equals(drug, StringComparison.OrdinalIgnoreCase)))
                    continue;

                if (Regex.IsMatch(clean, $@"\b{Regex.Escape(drug)}\b", RegexOptions.IgnoreCase))
                {
                    var idx = clean.IndexOf(drug, StringComparison.OrdinalIgnoreCase);
                    var beforeCtx = clean.Substring(Math.Max(0, idx - 35), Math.Min(35, idx));
                    if (Regex.IsMatch(beforeCtx, @"\b(?:already\s+took|i\s+took|patient\s+took|had\s+taken|taken\s+at\s+home|eduthen)\b", RegexOptions.IgnoreCase))
                        continue;

                    var snippet = clean.Substring(idx, Math.Min(80, clean.Length - idx));
                    var med = ParseMedicineClause(snippet, drug);
                    if (med != null && !result.Prescriptions.Any(p => p.drug_name.Equals(med.drug_name, StringComparison.OrdinalIgnoreCase)))
                    {
                        result.Prescriptions.Add(med);
                    }
                }
            }

            return result;
        }

        public static void EnrichWithPharmacyCodes(ParsedConsultationSpeech parsed, List<item_master>? pharmacyItems)
        {
            if (pharmacyItems == null || !pharmacyItems.Any()) return;
            foreach (var rx in parsed.Prescriptions)
            {
                if (rx.drug_code.HasValue) continue;
                var match = pharmacyItems.FirstOrDefault(i =>
                    (i.itemname ?? string.Empty).StartsWith(rx.drug_name, StringComparison.OrdinalIgnoreCase) ||
                    (i.itemname ?? string.Empty).Contains(rx.drug_name, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    rx.drug_name = match.itemname ?? rx.drug_name;
                    rx.drug_code = match.itemcode;
                }
            }
        }

        public static void DetectBodyRegions(string transcript, ParsedConsultationSpeech target)
        {
            if (string.IsNullOrWhiteSpace(transcript)) return;
            var t = transcript.ToLowerInvariant();
            void Add(string code) { if (!target.BodyRegions.Contains(code)) target.BodyRegions.Add(code); }

            if (t.Contains("right knee")) { Add("R_KNEE"); Add("KNEE"); }
            if (t.Contains("left knee")) { Add("L_KNEE"); Add("KNEE"); }
            if (t.Contains("chest")) Add("CHEST");
            if (t.Contains("abdomen") || t.Contains("stomach")) Add("ABDOMEN");
        }

        private static OpPrescriptionDetailModel? ParseMedicineClause(string clause, string forcedDrugName)
        {
            var text = clause.Trim();
            string doseUnit = "";
            var doseMatch = Regex.Match(text, @"\b(\d+(?:\.\d+)?)\s*(milligrams?|mg|mcg|grams?|g|ml|iu)\b", RegexOptions.IgnoreCase);
            if (doseMatch.Success)
            {
                var unit = doseMatch.Groups[2].Value.ToLowerInvariant();
                if (unit.StartsWith("milligram")) unit = "mg";
                else if (unit.StartsWith("gram")) unit = "g";
                doseUnit = $"{doseMatch.Groups[1].Value} {unit}";
            }

            int days = 3;
            var daysMatch = Regex.Match(text, @"\b(?:for\s+(?:up\s+to\s+)?)?(one|two|three|four|five|six|seven|ten|\d+)\s*days?\b", RegexOptions.IgnoreCase);
            if (daysMatch.Success) days = ParseNumberWord(daysMatch.Groups[1].Value) ?? 3;

            string freq = "OD";
            if (Regex.IsMatch(text, @"\b(TID|thrice|three times|every\s+(?:eight|8)\s+hours?|1[-:\s]+1[-:\s]+1)\b", RegexOptions.IgnoreCase)) freq = "TID";
            else if (Regex.IsMatch(text, @"\b(BD|BID|twice|two times|every\s+(?:twelve|12)\s+hours?|1[-:\s]+0[-:\s]+1)\b", RegexOptions.IgnoreCase)) freq = "BD";
            else if (Regex.IsMatch(text, @"\b(QID|four times|every\s+(?:six|6)\s+hours?)\b", RegexOptions.IgnoreCase)) freq = "QID";
            else if (Regex.IsMatch(text, @"\b(HS|bedtime|at\s+night)\b", RegexOptions.IgnoreCase)) freq = "HS";
            else if (Regex.IsMatch(text, @"\b(SOS|as\s+needed)\b", RegexOptions.IgnoreCase)) freq = "SOS";

            bool beforeFood = Regex.IsMatch(text, @"\bbefore\s+food\b", RegexOptions.IgnoreCase);
            bool afterFood = !beforeFood;

            var remarks = beforeFood ? "Before food" : "After food";
            if (Regex.IsMatch(text, @"\bas\s+needed\s+for\s+fever\b", RegexOptions.IgnoreCase)) remarks = "SOS for fever";
            else if (Regex.IsMatch(text, @"\ballergy", RegexOptions.IgnoreCase)) remarks = "At night (allergy)";

            return new OpPrescriptionDetailModel
            {
                drug_name = ToTitleCase(forcedDrugName),
                dose_unit = doseUnit,
                frequency = freq,
                days = days,
                duration = $"{days} Days",
                route = "ORAL",
                after_food = afterFood,
                before_food = beforeFood,
                morning = freq is "OD" or "BD" or "TID" or "QID" ? "1" : "0",
                afternoon = freq is "TID" or "QID" ? "1" : "0",
                evening = freq is "QID" ? "1" : "0",
                night = freq is "BD" or "TID" or "QID" or "HS" ? "1" : "0",
                notes = remarks
            };
        }

        private static int? ParseNumberWord(string token) => token.Trim().ToLowerInvariant() switch
        {
            "one" => 1,
            "two" => 2,
            "three" => 3,
            "four" => 4,
            "five" => 5,
            "six" => 6,
            "seven" => 7,
            "eight" => 8,
            "nine" => 9,
            "ten" => 10,
            _ => int.TryParse(token, out var n) ? n : null
        };

        private static string ToTitleCase(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return input;
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(input.ToLowerInvariant());
        }
    }
}
