const target = process.env.ADMIN_SERVICE_URL || 'https://localhost:17001';

module.exports = {
  '/api/': {
    target,
    changeOrigin: true,
    secure: false,
    logLevel: 'debug',
  },
};
