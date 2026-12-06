package com.clearshore.data.repository;

import com.clearshore.data.entity.CountryDeployment;
import org.springframework.data.jpa.repository.EntityGraph;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;
import java.util.Optional;

public interface CountryDeploymentRepository extends JpaRepository<CountryDeployment, Integer> {

  // The country is loaded together with the deployment, because the mapper reads it after the transaction.
  @EntityGraph(attributePaths = "country")
  List<CountryDeployment> findAllByOrderByCountryNameEnAsc();

  @Override
  @EntityGraph(attributePaths = "country")
  Optional<CountryDeployment> findById(Integer id);
}