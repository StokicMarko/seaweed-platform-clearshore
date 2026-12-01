package com.clearshore.data.service;

import com.clearshore.data.generated.CommonProto;
import com.clearshore.data.storage.FileStorage;
import com.google.protobuf.ByteString;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.springframework.stereotype.Component;

import java.io.IOException;
import java.io.InputStream;
import java.nio.file.NoSuchFileException;

/// Reads a stored file and sends it over gRPC as 64 KB chunks.
/// Used by every service that has to send a file (media files and request previews).
@Component
public class FileChunkStreamer {

  private static final int CHUNK_SIZE = 64 * 1024;

  private final FileStorage fileStorage;

  public FileChunkStreamer(FileStorage fileStorage) {
    this.fileStorage = fileStorage;
  }

  /// Sends the whole file and completes the stream.
  /// A missing file ends the stream with NOT_FOUND and notFoundMessage.
  public void stream(String storedFileName, String notFoundMessage,
      StreamObserver<CommonProto.FileChunk> out) {
    try (InputStream input = fileStorage.open(storedFileName)) {
      byte[] buffer = new byte[CHUNK_SIZE];
      int read;
      while ((read = input.read(buffer)) != -1) {
        out.onNext(CommonProto.FileChunk.newBuilder()
            .setData(ByteString.copyFrom(buffer, 0, read))
            .build());
      }
      out.onCompleted();
    } catch (NoSuchFileException e) {
      out.onError(Status.NOT_FOUND.withDescription(notFoundMessage).asRuntimeException());
    } catch (IllegalArgumentException e) {
      out.onError(Status.INVALID_ARGUMENT.withDescription(e.getMessage()).asRuntimeException());
    } catch (IOException e) {
      out.onError(Status.INTERNAL.withDescription(e.getMessage()).asRuntimeException());
    }
  }
}