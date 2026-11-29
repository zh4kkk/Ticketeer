export interface UserResponse {
  id: number
  login: string
  fullName: string
  role: 'Admin' | 'Cashier'
  groupId: number | null
  groupName: string | null
  isActive: boolean
  createdAt: string
}
export interface CreateUserRequest {
  login: string
  fullName: string
  password: string
  groupId: number | null
}
export interface UpdateUserRequest {
  login: string
  fullName: string
  groupId: number | null
  isActive: boolean
}
export interface ResetPasswordRequest {
  password: string
}
export interface GroupResponse {
  id: number
  name: string
  description: string | null
}
export interface GroupRequest {
  name: string
  description: string | null
}
export interface TopicResponse {
  id: number
  name: string
  description: string | null
}
export interface TopicRequest {
  name: string
  description: string | null
}
export interface AnswerOptionRequest {
  text: string
  isCorrect: boolean
}
export interface QuestionRequest {
  topicId: number
  text: string
  answerOptions: AnswerOptionRequest[]
}
export interface QuestionListResponse {
  id: number
  topicId: number
  topicName: string
  text: string
  createdAt: string
  answerOptionCount: number
}
export interface AnswerOptionResponse {
  id: number
  position: number
  text: string
  isCorrect: boolean
}
export interface QuestionResponse extends Omit<QuestionListResponse, 'answerOptionCount'> {
  answerOptions: AnswerOptionResponse[]
}
export interface TicketRequest {
  title: string
  description: string | null
  questionIds: number[]
}
export interface TicketListResponse {
  id: number
  title: string
  description: string | null
  createdAt: string
  questionCount: number
}
export interface TicketQuestionResponse {
  id: number
  position: number
  topicId: number
  topicName: string
  text: string
}
export interface TicketResponse {
  id: number
  title: string
  description: string | null
  createdAt: string
  questions: TicketQuestionResponse[]
}
export interface ExamRequest {
  title: string
  description: string | null
  questionIds: number[]
}
export interface ExamListResponse {
  id: number
  title: string
  description: string | null
  createdAt: string
  questionCount: number
}
export type ExamQuestionResponse = TicketQuestionResponse
export interface ExamResponse {
  id: number
  title: string
  description: string | null
  createdAt: string
  questions: ExamQuestionResponse[]
}
import type { StatisticsResponse } from './statistics'
export interface UserStatisticsResponse {
  userId: number
  login: string
  fullName: string
  groupId: number | null
  groupName: string | null
  isActive: boolean
  statistics: StatisticsResponse
}
export interface GroupStatisticsResponse {
  id: number
  name: string
  currentEmployeeCount: number
  currentActiveEmployeeCount: number
  completedTrainingCount: number
  finishedExamCount: number
  passedExamCount: number
  failedExamCount: number
  correctAnswers: number
  wrongAnswers: number
  correctAnswerPercentage: number
  examPassPercentage: number
}
