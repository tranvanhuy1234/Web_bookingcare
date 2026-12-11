import { connectPrivateHub } from './signalRService.js'
export const chatEvents = ['MessageReceived', 'MessageUpdated', 'MessageDeleted', 'MessageRead', 'ConversationUpdated', 'UnreadCountChanged', 'TypingStarted', 'TypingStopped', 'UserOnline', 'UserOffline']
export const connectChat = options => connectPrivateHub({ ...options, hubPath: '/hubs/chat', events: chatEvents })
