/** Mirrors HunarLink.Application.Features.Chat.DTOs */
export interface Conversation {
  requestId: string;
  providerId: string;
  requestTitle: string;
  otherName: string;
  myRole: "Requester" | "Provider";
  lastMessage: string;
  lastAtUtc: string;
  unreadCount: number;
}

export interface ChatMessage {
  id: string;
  body: string;
  /** Optional photo as a data URL. */
  imageDataUrl: string | null;
  isMine: boolean;
  createdAtUtc: string;
}

export interface ChatThread {
  requestId: string;
  providerId: string;
  requestTitle: string;
  requestStatus: string;
  otherName: string;
  myRole: "Requester" | "Provider";
  messages: ChatMessage[];
}
