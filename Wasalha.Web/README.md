# وصلها | واجهة Angular

## التشغيل المحلي

من مجلد `Wasalha.Web`:

```powershell
npm ci
npm start
```

الواجهة تعمل على `http://localhost:4200`. وكيل التطوير يوجّه طلبات `/api` إلى `https://localhost:7080`، وهو عنوان الباك إند في وضع التشغيل المحلي عبر HTTPS. لو عنوانه مختلف، اضبط `WASALHA_API_TARGET` قبل تشغيل الواجهة:

```powershell
$env:WASALHA_API_TARGET = 'http://localhost:5055'
npm start
```

- `/login` صفحة الدخول للإدارة والتجار والمندوبين. الرابط الرئيسي وروابط الدخول القديمة تحوّل إليها، والواجهة تفتح مساحة العمل حسب الدور الذي يرجعه الخادم.
- `/dashboard/deliveries` لإضافة المندوب وإسناد مناطق التغطية له. يبدأ الحساب بإحداثيات فارغة.
- `/courier` شاشة المندوب بعد الدخول. زر «تحديث موقعي» يطلب إذن الموقع من المتصفح ويحفظه للحساب الحالي من خلال `PUT /api/courier/location`.
- `/merchant/businesses` لأنشطة التاجر، و`/merchant/fields` لمجالات النشاط المسندة إليه. الإدارة تدير الدليل من `/dashboard/business-fields`.
- `/merchant/employees` لإضافة موظفي التاجر وتحديد الأنشطة المسندة لكل موظف. إسناد مجالات النشاط للتاجر يتم من شاشة تعديل حسابه في `/dashboard/merchants`.

قراءة بيانات التوصيل العامة متاحة بالمحافظة من `GET /api/public/orders/governorates`، ثم مدن المحافظة من `GET /api/public/orders/cities/{governorateId}`، ثم مناطق المدينة وسعر التوصيل من `GET /api/public/orders/areas/{cityId}`.

`npm run build` يبني النسخة الإنتاجية في `dist/wasalha-web/browser`. الاستضافة تحتاج توجيه `/api` إلى باك إند وصلها، ورد `index.html` على مسارات الواجهة.

## دورة الشغل في وصلها

| الطرف | دوره في النظام |
| --- | --- |
| العميل | الاسم ورقم التواصل محفوظان مع الطلب في الخادم. |
| التاجر والموظف | التاجر صاحب نشاط، والموظف يعمل على الأنشطة المعيّن عليها. ليهم مسار داخلي لإنشاء الطلبات. |
| فريق التشغيل والمندوب | فريق التشغيل يضيف المندوب ويحدد مناطق تغطيته. المندوب يحدّث موقعه بعد تسجيل الدخول. |
| المحاسب | يتابع عهدة النقد ومستحقات المندوب وحركات المحفظة وتسويتها. المرتجع والاستبدال ليهما طلب وحسابات منفصلة مرتبطة بالطلب الأصلي. |

رسوم التوصيل بتتحدد من المنطقة. الموديل الحالي فيه المحافظة والمدينة والمنطقة، وطلب التوصيل يشير إلى المنطقة.

## رسم صفحة الدخول

الرسم الأصلي محفوظ في `public/delivery-network.webp`، وتولّد بأداة توليد الصور المدمجة.

> Original hero illustration for a dark Arabic logistics console website, square composition, pure solid black background. Monochrome obsidian and cool gray fine CAD engineering drafting drawing, isometric imaginary city delivery network with a raised low-profile rectangular block, thin silver roads and neatly spaced small rectangular city blocks, precise lines, restrained sparse outlines. A single bright green circular tracking beacon on one route near center-right, no other color. Main drawing centered with generous negative space on all edges, fading only by reducing the density of lines, no glow, no gradients, no shadows. No text, no glyphs, no logos, no typography or interface. Sophisticated understated technical artwork.

رسم صفحة العميل محفوظ في `public/parcel-order.webp` واتولّد بالأداة المدمجة.

> Original website hero still life for a premium monochrome parcel courier service, wide panoramic aspect ratio 3:1. On a solid nearly black #08090b background, two premium black cardboard shipping cartons stacked, photographed close-up in an isometric angle, oriented to the right, the upper carton angled naturally. Matte textured charcoal wrapping with elegant pale gray edges that are clearly visible, one simple short strip of unprinted chalk white paper packing tape across top, no labels, no printed words anywhere. One small thin gray dashed routing line curved across the surface near the carton, no text, no logos, no green or colors. Minimal quiet graphite tones, dramatic but subdued photographic studio lighting, all objects grouped into center-left area with generous negative space on right. Crop intended for left-anchored art in a shipping order web hero. No interface elements, no abstract ambient light, no gradients extending beyond the subject's shadows.
