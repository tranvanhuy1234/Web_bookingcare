import { useCallback } from 'react'
import { reviewService } from '../services/reviewService.js'
import { useProfileDetail, useProfileList } from './useProfileQueries.js'
export function useReviewList(role) { return useProfileList(reviewService[role].list, { sortBy: 'CreatedAt', sortDirection: 'DESC', ...(role === 'admin' ? { moderationStatus: 0 } : {}) }) }
export function usePublicReviews(id) {
  const request = useCallback((query, signal) => reviewService.publicList(id, query, signal), [id])
  return useProfileList(request, { sortBy: 'CreatedAt', sortDirection: 'DESC' })
}
export function useReviewDetail(role, id) { return useProfileDetail(reviewService[role].detail, id) }
export function useReviewEligibility(id) { return useProfileDetail(reviewService.patient.eligibility, id) }
export function useRatingSummary(id) {
  const request = useCallback((_, signal) => id == null ? reviewService.doctor.summary(signal) : reviewService.publicSummary(id, signal), [id])
  return useProfileDetail(request, id)
}
