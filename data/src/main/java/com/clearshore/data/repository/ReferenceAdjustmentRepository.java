package com.clearshore.data.repository;

import com.clearshore.data.entity.ReferenceAdjustment;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;

import java.math.BigDecimal;
import java.util.Optional;

public interface ReferenceAdjustmentRepository extends JpaRepository<ReferenceAdjustment, Integer> {

  Optional<ReferenceAdjustment> findBySourceRequestId(int sourceRequestId);

  // Reads the reference_total view (country km + adjustments). The view always has exactly one row.
  @Query(value = "SELECT total_km AS \"totalKm\", years_of_experience AS \"yearsOfExperience\" FROM reference_total",
      nativeQuery = true)
  ReferenceTotalView readTotal();

  interface ReferenceTotalView {
    BigDecimal getTotalKm();

    Integer getYearsOfExperience();
  }
}