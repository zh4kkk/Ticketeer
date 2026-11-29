export interface StatisticsResponse {
  totalAttempts: number
  completedTrainingCount: number
  finishedExamCount: number
  passedExamCount: number
  failedExamCount: number
  correctAnswers: number
  wrongAnswers: number
  correctAnswerPercentage: number
  examPassPercentage: number
  totalPreparedTickets: number
  completedPreparedTickets: number
  preparedTicketsPercentage: number
}

export interface ActivityResponse {
  date: string
  loginCount: number
  completedTrainingCount: number
  finishedExamCount: number
}
