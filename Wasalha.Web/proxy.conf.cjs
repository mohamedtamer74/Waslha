const target = process.env.WASALHA_API_TARGET || 'https://localhost:7080';

module.exports = {
  '/api/**': {
    target,
    secure: false,
    changeOrigin: true,
    // مسارات قراءة الحسابات المشتركة بين نسخ الخادم المحلية.
    pathRewrite: {
      '^/api/Users/(GetAllUsers|GetAllMerchants|GetAllEmployees|GetAllDeliveries)(?=/?(?:\\?|$))': '/$1'
    }
  }
};
