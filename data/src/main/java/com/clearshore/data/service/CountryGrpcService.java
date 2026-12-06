package com.clearshore.data.service;

import com.clearshore.data.entity.CountryDeployment;
import com.clearshore.data.generated.CommonProto;
import com.clearshore.data.generated.CountryDataGrpc;
import com.clearshore.data.generated.CountryProto;
import com.clearshore.data.mapper.CountryMapper;
import com.clearshore.data.repository.CountryDeploymentRepository;
import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.dao.DataIntegrityViolationException;
import org.springframework.grpc.server.service.GrpcService;

import java.util.Optional;

@GrpcService
public class CountryGrpcService extends CountryDataGrpc.CountryDataImplBase {

  private static final Logger log = LoggerFactory.getLogger(CountryGrpcService.class);

  private final CountryDeploymentRepository countryDeploymentRepository;

  public CountryGrpcService(CountryDeploymentRepository countryDeploymentRepository) {
    this.countryDeploymentRepository = countryDeploymentRepository;
  }

  // Every country has a row from the seed, also at 0 km and 0 devices.
  @Override
  public void getMany(Empty request, StreamObserver<CountryProto.CountryDeploymentList> out) {
    out.onNext(CountryMapper.toProtoList(countryDeploymentRepository.findAllByOrderByCountryNameEnAsc()));
    out.onCompleted();
  }

  // Replaces all the data, so repeating it is safe. The photo is already saved by FileData.Save.
  // Photo not set = no photo. Info not set = three empty texts. The old photo file is deleted by .NET.
  @Override
  public void update(CountryProto.UpdateCountryDeploymentRequest r,
      StreamObserver<CountryProto.CountryDeployment> out) {
    try {
      Optional<CountryDeployment> found = countryDeploymentRepository.findById(r.getId());
      if (found.isEmpty()) {
        out.onError(Status.NOT_FOUND
            .withDescription("Country deployment " + r.getId() + " not found").asRuntimeException());
        return;
      }
      CommonProto.LocalizedText info = r.hasInfo() ? r.getInfo() : CommonProto.LocalizedText.getDefaultInstance();
      CountryDeployment deployment = found.get();
      deployment.replaceData(r.getKilometersOfMesh(), r.getNumberOfDevices(),
          r.hasPhotoStoredFileName() ? r.getPhotoStoredFileName() : null,
          info.getEn(), info.getEs(), info.getFr());
      out.onNext(CountryMapper.toProto(countryDeploymentRepository.saveAndFlush(deployment)));
      out.onCompleted();
    } catch (DataIntegrityViolationException | IllegalArgumentException e) {
      out.onError(Status.INVALID_ARGUMENT.withDescription(e.getMessage()).asRuntimeException());
    } catch (RuntimeException e) {
      log.error("Could not update the country deployment", e);
      out.onError(Status.INTERNAL.withDescription("Could not update the country deployment").asRuntimeException());
    }
  }
}