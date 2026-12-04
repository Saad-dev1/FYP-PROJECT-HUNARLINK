import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { ChatMessage, ChatThread, Conversation } from "../types/chat";

/** "me" means the caller is the provider side of the conversation. */
function threadPath(requestId: string, providerId: string) {
  return `/chats/${requestId}/${providerId}`;
}

export async function getConversations(): Promise<Conversation[]> {
  const response = await httpClient.get<ApiResponse<Conversation[]>>("/chats");
  return response.data.data ?? [];
}

export async function getThread(requestId: string, providerId: string): Promise<ChatThread> {
  const response = await httpClient.get<ApiResponse<ChatThread>>(threadPath(requestId, providerId));
  return response.data.data as ChatThread;
}

export async function sendMessage(
  requestId: string,
  providerId: string,
  body: string,
  imageDataUrl?: string | null,
): Promise<ChatMessage> {
  const response = await httpClient.post<ApiResponse<ChatMessage>>(threadPath(requestId, providerId), {
    body,
    imageDataUrl: imageDataUrl ?? null,
  });
  return response.data.data as ChatMessage;
}
