package com.clearshore.data.repository;

import com.clearshore.data.entity.NewsItem;
import org.springframework.data.jpa.repository.EntityGraph;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;
import java.util.Optional;

public interface NewsRepository extends JpaRepository<NewsItem, Integer> {

  // The files are loaded together with the item, because the mapper reads them after the transaction.
  @EntityGraph(attributePaths = "files")
  List<NewsItem> findAllByOrderByPublishedAtDesc();

  @EntityGraph(attributePaths = "files")
  Optional<NewsItem> findBySourceRequestId(int sourceRequestId);

  // The files are loaded too: update replaces them and the mapper reads them after the transaction.
  @Override
  @EntityGraph(attributePaths = "files")
  Optional<NewsItem> findById(Integer id);
}