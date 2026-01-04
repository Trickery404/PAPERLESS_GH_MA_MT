export interface Document {
  id: string;
  title: string;
  content: string;
  summary?: string;
  createdAt: string;
  tags?: Tag[];
}
export interface Tag {
  id: number;
  name: string;
  color?: string;
}
