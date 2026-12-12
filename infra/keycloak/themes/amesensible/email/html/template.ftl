<#-- Mise en page des e-mails. Styles en ligne et tableaux : beaucoup de messageries ignorent le reste. -->
<#macro emailLayout>
<!DOCTYPE html>
<html lang="${locale.language}" dir="${(ltr)?then('ltr','rtl')}">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <meta name="color-scheme" content="light">
    <style>
        .content p { margin: 0 0 16px; }
        .content a { display: inline-block; padding: 13px 24px; border-radius: 999px; background: #d93a4a; color: #ffffff !important; font-weight: bold; text-decoration: none; }
    </style>
</head>
<body style="margin:0;padding:0;background:#f5f6fa;">
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f5f6fa;">
    <tr><td align="center" style="padding:24px 12px;">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#ffffff;border:1px solid #dde0ea;border-radius:18px;overflow:hidden;font-family:'Atkinson Hyperlegible Next',Verdana,Arial,sans-serif;">
            <tr><td style="background:#1d2240;color:#f5f6fa;padding:16px 28px;font-size:20px;font-weight:bold;">
                <span style="color:#d93a4a;">&#9829;</span> ÂmeSensible
            </td></tr>
            <tr><td class="content" style="padding:28px;color:#1d2240;font-size:17px;line-height:1.55;">
                <#nested>
            </td></tr>
        </table>
    </td></tr>
</table>
</body>
</html>
</#macro>
