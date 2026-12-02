package com.clearshore.data.repository;

import com.clearshore.data.entity.ChangeRequest;
import com.clearshore.data.entity.ChangeStatus;
import com.clearshore.data.entity.ChangeTarget;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.List;

// Repository:  reads and writes change requests in the database.
// JpaRepository -> findById, existsById and deleteById | without writing
public interface ChangeRequestRepository extends JpaRepository<ChangeRequest, Integer> {

  @Query("""
           select c from ChangeRequest c
           where (:targetType is null or c.targetType = :targetType)
             and (:targetId is null or c.targetId = :targetId)
             and (:status is null or c.status = :status)
             and (:requestedBy is null or c.requestedBy = :requestedBy)
           order by c.createdAt desc
           """)
  List<ChangeRequest> findFiltered(@Param("targetType") ChangeTarget targetType,
                                   @Param("targetId") Integer targetId,
                                   @Param("status") ChangeStatus status,
                                   @Param("requestedBy") Integer requestedBy);
}