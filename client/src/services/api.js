import axios from "axios";

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || "http://localhost:5039",
  timeout:  300000,
});

export async function uploadPdf(file) {
  const formData = new FormData();
  formData.append("file", file);
  const response = await api.post("/api/documents", formData);
  return response.data;
}

export async function askQuestion(documentId, question) {
  const response = await api.post("/api/chat", { documentId, question });
  return response.data;
}

export default api;
