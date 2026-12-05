package com.clearshore.data.service;

import com.clearshore.data.entity.NewsItem;
import com.clearshore.data.generated.CommonProto;
import com.clearshore.data.generated.NewsDataGrpc;
import com.clearshore.data.generated.NewsProto;
import com.clearshore.data.mapper.NewsMapper;
import com.clearshore.data.repository.NewsRepository;
import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;
import io.grpc.StatusRuntimeException;
import java.util.List;

import java.util.Optional;

@GrpcService
public class NewsGrpcService extends NewsDataGrpc.NewsDataImplBase {

  private static final Logger log = LoggerFactory.getLogger(NewsGrpcService.class);

  private final NewsRepository newsRepository;

  public NewsGrpcService(NewsRepository newsRepository) {
    this.newsRepository = newsRepository;
  }

  @Override
  public void getMany(Empty request, StreamObserver<NewsProto.NewsList> out) {
    out.onNext(NewsMapper.toProtoList(newsRepository.findAllByOrderByPublishedAtDesc()));
    out.onCompleted();
  }

  // Safe to repeat: the same source_request_id returns the item it already made.
  // The files are already saved by FileData.Save; this only stores their names.
  @Override
  public void create(NewsProto.CreateNewsRequest r, StreamObserver<NewsProto.NewsItem> out) {
    try {
      if (r.getSourceRequestId() <= 0) {
        throw new IllegalArgumentException("A news item needs a source_request_id");
      }
      Optional<NewsItem> existing = newsRepository.findBySourceRequestId(r.getSourceRequestId());
      if (existing.isPresent()) {
        reply(out, existing.get());
        return;
      }
      if (!r.hasTitle() || !r.hasText()) {
        throw new IllegalArgumentException("A news item needs a title and a text");
      }
      CommonProto.LocalizedText title = r.getTitle();
      CommonProto.LocalizedText text = r.getText();
      NewsItem news = new NewsItem(
          title.getEn(), title.getEs(), title.getFr(),
          text.getEn(), text.getEs(), text.getFr(),
          r.getSourceRequestId());
      for (NewsProto.MediaFile file : r.getFilesList()) {
        news.addFile(file.getOriginalFileName(), file.getStoredFileName(), file.getContentType());
      }
      reply(out, newsRepository.save(news));
    } catch (DataIntegrityViolationException e) {
      // Two identical creates at the same time: the other one won, so return its item.
      Optional<NewsItem> winner = newsRepository.findBySourceRequestId(r.getSourceRequestId());
      if (winner.isPresent()) {
        reply(out, winner.get());
      } else {
        out.onError(Status.INVALID_ARGUMENT.withDescription(e.getMessage()).asRuntimeException());
      }
    } catch (IllegalArgumentException e) {
      out.onError(Status.INVALID_ARGUMENT.withDescription(e.getMessage()).asRuntimeException());
    } catch (RuntimeException e) {
      log.error("Could not create the news item", e);
      out.onError(Status.INTERNAL.withDescription("Could not create the news item").asRuntimeException());
    }
  }

  @Override
  public void getSingle(NewsProto.NewsId r, StreamObserver<NewsProto.NewsItem> out) {
    Optional<NewsItem> found = newsRepository.findById(r.getId());
    if (found.isEmpty()) {
      out.onError(notFound(r.getId()));
      return;
    }
    reply(out, found.get());
  }

  // Safe to repeat: it replaces title, text and files, so the same request gives the same result.
  // Java only stores. Which old stored files may be deleted is decided by the .NET server.
  @Override
  public void update(NewsProto.UpdateNewsRequest r, StreamObserver<NewsProto.NewsItem> out) {
    try {
      if (!r.hasTitle() || !r.hasText()) {
        throw new IllegalArgumentException("A news item needs a title and a text");
      }
      Optional<NewsItem> found = newsRepository.findById(r.getId());
      if (found.isEmpty()) {
        out.onError(notFound(r.getId()));
        return;
      }
      CommonProto.LocalizedText title = r.getTitle();
      CommonProto.LocalizedText text = r.getText();
      List<String[]> files = r.getFilesList().stream()
          .map(f -> new String[] {f.getOriginalFileName(), f.getStoredFileName(), f.getContentType()})
          .toList();
      NewsItem news = found.get();
      news.update(title.getEn(), title.getEs(), title.getFr(),
          text.getEn(), text.getEs(), text.getFr(), files);
      reply(out, newsRepository.saveAndFlush(news));
    } catch (DataIntegrityViolationException | IllegalArgumentException e) {
      out.onError(Status.INVALID_ARGUMENT.withDescription(e.getMessage()).asRuntimeException());
    } catch (RuntimeException e) {
      log.error("Could not update the news item", e);
      out.onError(Status.INTERNAL.withDescription("Could not update the news item").asRuntimeException());
    }
  }

  // Safe to repeat: a missing id is not an error. Only the row and its file links go;
  // the files themselves are deleted by the .NET server.
  @Override
  public void delete(NewsProto.NewsId r, StreamObserver<Empty> out) {
    try {
      newsRepository.findById(r.getId()).ifPresent(newsRepository::delete);
      out.onNext(Empty.getDefaultInstance());
      out.onCompleted();
    } catch (RuntimeException e) {
      log.error("Could not delete the news item", e);
      out.onError(Status.INTERNAL.withDescription("Could not delete the news item").asRuntimeException());
    }
  }

  private static StatusRuntimeException notFound(int id) {
    return Status.NOT_FOUND.withDescription("News " + id + " not found").asRuntimeException();
  }

  private static void reply(StreamObserver<NewsProto.NewsItem> out, NewsItem item) {
    out.onNext(NewsMapper.toProto(item));
    out.onCompleted();
  }
}