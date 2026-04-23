export const environment = {
  production: true,
  apiUrl: '/api',
  signalRUrl: '/hubs/notifications',
  // RabbitMQ Web STOMP settings (configure for production)
  rabbitMQUrl: 'wss://your-rabbitmq-server/ws',
  rabbitMQUser: '',  // Use auth tokens in production
  rabbitMQPassword: ''
};
