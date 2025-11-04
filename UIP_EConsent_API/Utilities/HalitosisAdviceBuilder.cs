using System.Text;
using System.Collections.Generic;

namespace UIP_EConsent_API.Utilities
{
    public static class HalitosisAdviceBuilder
    {
        public static string BuildPersonalizedAdviceHtml(
            List<(string questionEn, string questionVi, string adviceEn, string adviceVi, int score)> personalizedDetails,
            string lang
        )
        {
            var sb = new StringBuilder();
            for (int i = 0; i < personalizedDetails.Count; i++)
            {
                var item = personalizedDetails[i];
                sb.Append($"<p style='color: #1396CF'><b>{i + 1}. " + (lang == "vi" ? item.questionVi : item.questionEn) + "</b></p>");
                sb.Append("<p><b>•</b> " + (lang == "vi" ? item.adviceVi : item.adviceEn) + "</p>");
            }
            return sb.ToString();
        }

        public static string BuildHalitosisAdviceHtml(
            int totalScore,
            string severityEn,
            string severityVi,
            List<(string questionEn, string questionVi, string adviceEn, string adviceVi, int score)> personalizedDetails,
            string lang // "en" hoặc "vi"
        )
        {
            var sb = new StringBuilder();
            if (lang == "vi")
            {
                sb.Append("<html><body><div style='margin: 0; padding: 0;background-color: #d3d3d3;'><table width='600' border='0' cellspacing='0' cellpadding='0' align='center' style='font-family: Arial, sans-serif;'><tr><td><table width='100%' cellpadding='0' cellspacing='0' border='0' style='background-color: #fff;'>");
                sb.Append("<tr><td> <img src='[HEADER_IMAGE]' alt='FVH Banner' style='display: block; width: 100%; height: auto;'></td></tr>");
                sb.Append("<tr><td style='padding: 0px; 10px'><p style='font-size: 20px; text-align:center; color: #29A274; font-weight: 600;'>Tự đánh giá: nguy cơ hôi miệng</p></td></tr>");
                sb.Append("<tr><td style='padding: 0px 20px ; font-size: 14px;'>");
                sb.Append("<p>Chào bạn,</p>");
                sb.Append("<p>Cảm ơn bạn đã dành thời gian thực hiện bảng khảo sát về tình trạng hơi thở của mình.</p>");
                sb.Append($"<p><b>• Tổng điểm:</b> {totalScore} (từ 15 câu hỏi)<br><b>• Mức độ nguy cơ:</b> <b>{severityVi}</b></p><hr>");
                if (totalScore <= 2)
                {
                    sb.Append("<p>Câu trả lời của bạn cho thấy thói quen vệ sinh răng miệng hiện tại của bạn nhìn chung là tốt, dẫn đến tổng điểm nguy cơ ở mức " + severityVi.ToLower() + ".</p>");
                    sb.Append("<p>Để duy trì tình trạng tích cực này và nâng cao hơn nữa sức khỏe răng miệng của bạn, vui lòng xem xét các khuyến nghị sau:</p>");
                    if (totalScore <= 2)
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlMinimal(lang));
                    else if (totalScore <= 18)
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlModerate(lang));
                    else
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlSevere(lang));
                    sb.Append("<p>Hy vọng rằng những kết quả và lời khuyên phía trên sẽ giúp bạn hiểu rõ hơn về mức độ nguy cơ bị hôi miệng cũng như hướng xử trí phù hợp. Bạn không đơn độc trong hành trình cải thiện hơi thở – đây không chỉ là vấn đề về răng miệng mà đôi khi còn phản ánh sức khỏe toàn thân. Đừng lo lắng – chúng tôi luôn đồng hành cùng bạn và sẽ hỗ trợ bạn với những phương pháp điều trị phù hợp và hiệu quả.<br /><br /><br />Chúc bạn luôn tự tin, khỏe mạnh và có một nụ cười rạng rỡ!</p>");
                }
                else if (personalizedDetails.Count == 0 && totalScore < 15)
                {
                    sb.Append("<p>Câu trả lời của bạn cho thấy thói quen vệ sinh răng miệng hiện tại của bạn nhìn chung là tốt, dẫn đến tổng điểm nguy cơ ở mức " + severityVi.ToLower() + ".</p>");
                    sb.Append("<p>Để duy trì tình trạng tích cực này và nâng cao hơn nữa sức khỏe răng miệng của bạn, vui lòng xem xét các khuyến nghị sau:</p>");
                    if (totalScore <= 2)
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlMinimal(lang));
                    else if (totalScore <= 18)
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlModerate(lang));
                    else
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlSevere(lang));
                    sb.Append("<p>Hy vọng rằng những kết quả và lời khuyên phía trên sẽ giúp bạn hiểu rõ hơn về mức độ nguy cơ bị hôi miệng cũng như hướng xử trí phù hợp. Bạn không đơn độc trong hành trình cải thiện hơi thở – đây không chỉ là vấn đề về răng miệng mà đôi khi còn phản ánh sức khỏe toàn thân. Đừng lo lắng – chúng tôi luôn đồng hành cùng bạn và sẽ hỗ trợ bạn với những phương pháp điều trị phù hợp và hiệu quả.<br /><br /><br />Chúc bạn luôn tự tin, khỏe mạnh và có một nụ cười rạng rỡ!</p>");
                }
                else
                {
                    sb.Append("<p><b>Câu trả lời của bạn cho thấy có một số yếu tố có thể đang góp phần gây nên tình trạng hôi miệng.</b></p>");
                    sb.Append("<p>Dưới đây là một số lời khuyên cá nhân hoá theo câu trả lời của bạn, hy vọng sẽ giúp bạn hiểu rõ hơn và cải thiện tình trạng này.</p>");
                    sb.Append(BuildPersonalizedAdviceHtml(personalizedDetails, lang));
                    if (totalScore <= 18 && personalizedDetails.Count > 0)
                    {
                        sb.Append("<hr>");
                        sb.Append("<p><b>Tuy nhiên, với mức nguy cơ hiện tại là '" + severityVi + "', bạn cần tiếp tục cải thiện sức khỏe răng miệng của mình:</b></p>");
                        if (totalScore <= 2)
                            sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlMinimal(lang));
                        else if (totalScore <= 18)
                            sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlModerate(lang));
                        else
                            sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlSevere(lang));
                    }
                    sb.Append("<p>Hy vọng rằng những kết quả và lời khuyên phía trên sẽ giúp bạn hiểu rõ hơn về mức độ nguy cơ bị hôi miệng cũng như hướng xử trí phù hợp. Bạn không đơn độc trong hành trình cải thiện hơi thở – đây không chỉ là vấn đề về răng miệng mà đôi khi còn phản ánh sức khỏe toàn thân. Đừng lo lắng – chúng tôi luôn đồng hành cùng bạn và sẽ hỗ trợ bạn với những phương pháp điều trị phù hợp và hiệu quả.<br /><br /><br />Chúc bạn luôn tự tin, khỏe mạnh và có một nụ cười rạng rỡ!</p>");
                }
                sb.Append("</td></tr>");
                sb.Append(GetFooterHtml(lang));
                sb.Append("</table></td></tr></table></div></body></html>");
                return sb.ToString();
            }
            else
            {
                sb.Append("<html><body><div style='margin: 0; padding: 0;background-color: #d3d3d3;'><table width='600' border='0' cellspacing='0' cellpadding='0' align='center' style='font-family: Arial, sans-serif;'><tr><td><table width='100%' cellpadding='0' cellspacing='0' border='0' style='background-color: #fff;'>");
                sb.Append("<tr><td> <img src='[HEADER_IMAGE]' alt='FVH Banner' style='display: block; width: 100%; height: auto;'></td></tr>");
                sb.Append("<tr><td style='padding: 0px; 10px'><p style='font-size: 20px; text-align:center; color: #29A274; font-weight: 600;'>Self-assessment on your risk of bad breath (halitosis)</p></td></tr>");
                sb.Append("<tr><td style='padding: 0px 20px ; font-size: 14px;'>");
                sb.Append("<p>Hello,</p>");
                sb.Append("<p>Thank you for taking the time to complete this self-assessment regarding your breath.</p>");
                sb.Append($"<p><b>• Total Score:</b> {totalScore} (from 15 questions)<br><b>• Risk Level:</b> <b>{severityEn}</b></p><hr>");

                if (totalScore <= 2)
                {
                    sb.Append("<p>Your responses suggest your current oral hygiene habits are generally good, leading to a " + severityEn.ToLower() + " overall risk score.</p>");
                    sb.Append("<p>To maintain this positive state and further enhance your oral well-being, please consider these recommendations:</p>");
                    if (totalScore <= 2)
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlMinimal(lang));
                    else if (totalScore <= 18)
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlModerate(lang));
                    else
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlSevere(lang));
                }
                else if (personalizedDetails.Count == 0 && totalScore < 15)
                {
                    sb.Append("<p>Your responses suggest your current oral hygiene habits are generally good, leading to a " + severityEn.ToLower() + " overall risk score.</p>");
                    sb.Append("<p>To maintain this positive state and further enhance your oral well-being, please consider these recommendations:</p>");
                    if (totalScore <= 2)
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlMinimal(lang));
                    else if (totalScore <= 18)
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlModerate(lang));
                    else
                        sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlSevere(lang));
                }
                else
                {
                    sb.Append("<p><b>Your responses indicate some factors that may be contributing to halitosis.</b></p>");
                    sb.Append("<p>Below are some personalized recommendations based on your answers, which we hope will help you better understand and improve your condition.</p>");
                    sb.Append(BuildPersonalizedAdviceHtml(personalizedDetails, lang));

                    if (totalScore <= 18 && personalizedDetails.Count > 0)
                    {
                        sb.Append("<hr>");
                        sb.Append("<p><b>However, with your current risk level of '" + severityEn + "', you need to further improve your oral health:</b></p>");
                        if (totalScore <= 2)
                            sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlMinimal(lang));
                        else if (totalScore <= 18)
                            sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlModerate(lang));
                        else
                            sb.Append(HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlSevere(lang));
                    }
                }

                sb.Append("<p>We hope that the results and advice above have helped you better understand your risk of bad breath and suggested practical solutions. You're not alone in your journey to improve your breath — this is not only an oral health concern but can also be a sign of an underlying systemic condition. Don't worry — we're here to support you every step of the way, with the right and effective treatment options.</p>");
                sb.Append("<p>Wishing you continued confidence, good health, and a bright smile!</p>");
                sb.Append("</td></tr>");
                sb.Append(GetFooterHtml(lang));
                sb.Append("</table></td></tr></table></div></body></html>");
                return sb.ToString();
            }
        }


        public static string GeneralAdviceBulletsHtmlMinimal(string lang)
        {
            if (lang == "vi")
            {
                return @"<ul>
  <li>Tiếp tục duy trì vệ sinh răng miệng hiện tại, chải răng đúng cách hai lần mỗi ngày.</li>
  <li>Giữ thói quen dùng chỉ nha khoa và làm sạch lưỡi nhẹ nhàng.</li>
  <li>Khám nha định kỳ mỗi 6 tháng để theo dõi và duy trì tình trạng tốt hiện tại.</li>
</ul>";
            }
            else
            {
                return @"<ul>
  <li>Maintain your current oral hygiene routine by brushing twice a day with proper technique.</li>
  <li>Keep using dental floss and gently clean your tongue regularly.</li>
  <li>Visit your dentist every 6 months to sustain your current good condition.</li>
</ul>";
            }
        }

        public static string GeneralAdviceBulletsHtmlModerate(string lang)
        {
            if (lang == "vi")
            {
                return @"<ul>
  <li>Chải răng kỹ hơn, đặc biệt sau các bữa ăn chính và trước khi ngủ.</li>
  <li>Dùng chỉ nha khoa hàng ngày để loại bỏ thức ăn thừa giữa các răng.</li>
  <li>Tăng cường uống nước và hạn chế thực phẩm gây khô miệng.</li>
  <li>Xem xét làm sạch lưỡi bằng dụng cụ chuyên dụng.</li>
  <li>Đặt lịch khám nha khoa để kiểm tra và làm sạch chuyên sâu.</li>
</ul>";
            }
            else
            {
                return @"<ul>
  <li>Brush more thoroughly, especially after main meals and before bedtime.</li>
  <li>Floss daily to remove food debris between teeth.</li>
  <li>Increase water intake and avoid foods that dry your mouth.</li>
  <li>Consider using a tongue scraper for better hygiene.</li>
  <li>Schedule a dental check-up for cleaning and evaluation.</li>
</ul>";
            }
        }

        public static string GeneralAdviceBulletsHtmlSevere(string lang)
        {
            if (lang == "vi")
            {
                return @"<ul>
  <li>Cần cải thiện toàn diện thói quen vệ sinh răng miệng hàng ngày.</li>
  <li>Tránh thực phẩm và đồ uống có thể gây mùi hoặc khô miệng.</li>
  <li>Hạn chế hút thuốc, cà phê, rượu bia.</li>
  <li>Khám chuyên sâu tại cơ sở y tế để xác định nguyên nhân và điều trị phù hợp.</li>
  <li>Xem xét tư vấn từ bác sĩ chuyên khoa nếu tình trạng kéo dài.</li>
</ul>";
            }
            else
            {
                return @"<ul>
  <li>Make comprehensive improvements to your daily oral hygiene habits.</li>
  <li>Avoid foods and drinks that may cause odor or dry mouth.</li>
  <li>Reduce or eliminate smoking, coffee, and alcohol.</li>
  <li>Seek a professional evaluation to identify the root causes and get proper treatment.</li>
  <li>Consider consulting a specialist if the condition persists.</li>
</ul>";
            }
        }

        private static string GetFooterHtml(string lang)
        {
            if (lang == "vi")
            {
                return "<tr><td style=\"background-color: #F2F2F2; padding: 10px 20px;\">" +
                       "<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"table-layout: fixed;\">" +
                       "<tr><td style=\"font-size: 12px; line-height: 1.5; text-align: left;\">" +
                       "<div style='font-size:14px;line-height:1.6;'>" +
                       "<b style='color: #29A274'>Bệnh viện FV</b><br />" +
                       "Địa chỉ: 6 Nguyễn Lương Bằng Phường Tân Mỹ, Tp. HCM, Việt Nam<br />" +
                       "Điện thoại: (028) 35 11 33 33<br />" +
                       "Cấp cứu: (028) 35 11 35 00<br />" +
                       "Email: information@fvhospital.com<br />" +
                       "</div></td></tr></table></td></tr>";
            }
            else
            {
                return "<tr><td style=\"background-color: #F2F2F2; padding: 10px 20px\">" +
                       "<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"table-layout: fixed;\">" +
                       "<tr><td style=\"font-size: 12px; line-height: 1.5; text-align: left;\">" +
                       "<div style='font-size:14px;line-height:1.6;'>" +
                       "<b style='color: #29A274'>FV Hospital</b><br />" +
                       "Address: 6 Nguyen Luong Bang St. Tan My Ward, Ho Chi Minh City, Vietnam<br />" +
                       "Tel: (028) 35 11 33 33<br />" +
                       "Emergency: (028) 35 11 35 00<br />" +
                       "Email: information@fvhospital.com<br />" +
                       "</div></td></tr></table></td></tr>";
            }
        }
    }
}